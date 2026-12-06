using System.Buffers.Binary;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lume.Protection.Core;

namespace Lume.Protection.Dns;

public sealed class DnsProxyServer
{
    private static readonly TimeSpan UpstreamTimeout = TimeSpan.FromSeconds(5);

    private readonly IPEndPoint _listenEndpoint;
    private readonly IPEndPoint _upstreamEndpoint;
    private readonly IReadOnlyList<DomainRule> _rules;
    private readonly DomainPolicyEvaluator _policyEvaluator = new();

    public DnsProxyServer(
        IPEndPoint listenEndpoint,
        IPEndPoint upstreamEndpoint,
        IReadOnlyList<DomainRule> rules)
        : this(listenEndpoint, upstreamEndpoint, rules, allowLoopbackUpstreamForTesting: false)
    {
    }

    internal DnsProxyServer(
        IPEndPoint listenEndpoint,
        IPEndPoint upstreamEndpoint,
        IReadOnlyList<DomainRule> rules,
        bool allowLoopbackUpstreamForTesting)
    {
        if (!IPAddress.IsLoopback(listenEndpoint.Address))
        {
            throw new ArgumentException("The development proxy must listen on loopback only.", nameof(listenEndpoint));
        }

        if (IPAddress.IsLoopback(upstreamEndpoint.Address) &&
            (!allowLoopbackUpstreamForTesting || listenEndpoint.Equals(upstreamEndpoint)))
        {
            throw new ArgumentException("The upstream resolver cannot be a loopback address.", nameof(upstreamEndpoint));
        }

        _listenEndpoint = listenEndpoint;
        _upstreamEndpoint = upstreamEndpoint;
        _rules = rules;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var udpListener = new UdpClient(_listenEndpoint);
        using var tcpListener = new TcpListener(_listenEndpoint);
        tcpListener.Start();

        Console.WriteLine($"Lume local DNS proof of concept: {_listenEndpoint}");
        Console.WriteLine($"Upstream resolver: {_upstreamEndpoint}");
        Console.WriteLine($"Loaded {_rules.Count} local rule(s). No system DNS settings were changed.");
        Console.WriteLine("Query names are not logged. Press Ctrl+C to stop.");

        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var udpTask = RunUdpLoopAsync(udpListener, linkedCancellation.Token);
        var tcpTask = RunTcpLoopAsync(tcpListener, linkedCancellation.Token);

        try
        {
            await Task.WhenAll(udpTask, tcpTask);
        }
        catch
        {
            await linkedCancellation.CancelAsync();
            throw;
        }
    }

    private async Task RunUdpLoopAsync(UdpClient listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            UdpReceiveResult request;
            try
            {
                request = await listener.ReceiveAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            if (!IPAddress.IsLoopback(request.RemoteEndPoint.Address))
            {
                continue;
            }

            _ = ProcessUdpRequestAsync(listener, request, cancellationToken);
        }
    }

    private async Task ProcessUdpRequestAsync(
        UdpClient listener,
        UdpReceiveResult request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await ProcessQueryAsync(request.Buffer, useTcpUpstream: false, cancellationToken);
            if (response.Length > 0)
            {
                await listener.SendAsync(response.AsMemory(), request.RemoteEndPoint, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (SocketException)
        {
            // Per-query network failures are returned as SERVFAIL by ProcessQueryAsync.
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunTcpLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (SocketException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            _ = ProcessTcpClientAsync(client, cancellationToken);
        }
    }

    private async Task ProcessTcpClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            if (client.Client.RemoteEndPoint is not IPEndPoint remote || !IPAddress.IsLoopback(remote.Address))
            {
                return;
            }

            try
            {
                var stream = client.GetStream();
                while (!cancellationToken.IsCancellationRequested)
                {
                    var lengthBuffer = new byte[sizeof(ushort)];
                    if (!await TryReadExactlyAsync(stream, lengthBuffer, cancellationToken))
                    {
                        return;
                    }

                    var requestLength = BinaryPrimitives.ReadUInt16BigEndian(lengthBuffer);
                    if (requestLength < 12)
                    {
                        await WriteTcpResponseAsync(stream, DnsPacketCodec.CreateFormatErrorResponse([]), cancellationToken);
                        return;
                    }

                    var request = new byte[requestLength];
                    if (!await TryReadExactlyAsync(stream, request, cancellationToken))
                    {
                        return;
                    }

                    var response = await ProcessQueryAsync(request, useTcpUpstream: true, cancellationToken);
                    if (response.Length == 0)
                    {
                        return;
                    }

                    await WriteTcpResponseAsync(stream, response, cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (IOException)
            {
            }
            catch (SocketException)
            {
            }
        }
    }

    private async Task<byte[]> ProcessQueryAsync(
        byte[] request,
        bool useTcpUpstream,
        CancellationToken cancellationToken)
    {
        if (!DnsPacketCodec.TryReadQuestion(request, out var question) || question is null)
        {
            return DnsPacketCodec.CreateFormatErrorResponse(request);
        }

        if (question.Class == 1)
        {
            try
            {
                var decision = _policyEvaluator.Evaluate(question.Name, _rules);
                if (decision.Decision == DomainDecision.Block)
                {
                    return DnsPacketCodec.CreateBlockedResponse(request);
                }
            }
            catch (ArgumentException)
            {
                // Service names and other non-hostname labels are not matched against host rules.
            }
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(UpstreamTimeout);

        try
        {
            return useTcpUpstream
                ? await ForwardTcpAsync(request, timeout.Token)
                : await ForwardUdpAsync(request, timeout.Token);
        }
        catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException)
        {
            return DnsPacketCodec.CreateServerFailureResponse(request);
        }
    }

    private async Task<byte[]> ForwardUdpAsync(byte[] request, CancellationToken cancellationToken)
    {
        using var upstream = new UdpClient(_upstreamEndpoint.AddressFamily);
        upstream.Connect(_upstreamEndpoint);
        await upstream.SendAsync(request.AsMemory(), cancellationToken);
        var result = await upstream.ReceiveAsync(cancellationToken);

        if (result.Buffer.Length < 12 ||
            BinaryPrimitives.ReadUInt16BigEndian(result.Buffer.AsSpan(0, 2)) != BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(0, 2)) ||
            (BinaryPrimitives.ReadUInt16BigEndian(result.Buffer.AsSpan(2, 2)) & 0x8000) == 0)
        {
            throw new IOException("The upstream DNS response did not match the request.");
        }

        return result.Buffer;
    }

    private async Task<byte[]> ForwardTcpAsync(byte[] request, CancellationToken cancellationToken)
    {
        using var upstream = new TcpClient(_upstreamEndpoint.AddressFamily);
        await upstream.ConnectAsync(_upstreamEndpoint.Address, _upstreamEndpoint.Port, cancellationToken);
        var stream = upstream.GetStream();
        await WriteTcpResponseAsync(stream, request, cancellationToken);

        var lengthBuffer = new byte[sizeof(ushort)];
        if (!await TryReadExactlyAsync(stream, lengthBuffer, cancellationToken))
        {
            throw new IOException("The upstream DNS connection closed without a response.");
        }

        var responseLength = BinaryPrimitives.ReadUInt16BigEndian(lengthBuffer);
        if (responseLength < 12)
        {
            throw new IOException("The upstream DNS response was too short.");
        }

        var response = new byte[responseLength];
        if (!await TryReadExactlyAsync(stream, response, cancellationToken))
        {
            throw new IOException("The upstream DNS response was incomplete.");
        }

        if (BinaryPrimitives.ReadUInt16BigEndian(response.AsSpan(0, 2)) != BinaryPrimitives.ReadUInt16BigEndian(request.AsSpan(0, 2)) ||
            (BinaryPrimitives.ReadUInt16BigEndian(response.AsSpan(2, 2)) & 0x8000) == 0)
        {
            throw new IOException("The upstream DNS response did not match the request.");
        }

        return response;
    }

    private static async Task<bool> TryReadExactlyAsync(
        Stream stream,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[offset..], cancellationToken);
            if (read == 0)
            {
                return false;
            }

            offset += read;
        }

        return true;
    }

    private static async Task WriteTcpResponseAsync(
        Stream stream,
        byte[] message,
        CancellationToken cancellationToken)
    {
        if (message.Length is < 12 or > ushort.MaxValue)
        {
            throw new IOException("The DNS message length is invalid for TCP transport.");
        }

        var frame = new byte[message.Length + sizeof(ushort)];
        BinaryPrimitives.WriteUInt16BigEndian(frame.AsSpan(0, sizeof(ushort)), (ushort)message.Length);
        message.CopyTo(frame.AsMemory(sizeof(ushort)));
        await stream.WriteAsync(frame, cancellationToken);
    }

    public static IPEndPoint DiscoverConfiguredUpstream()
    {
        var candidates = NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up &&
                              network.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .SelectMany(network =>
            {
                try
                {
                    return network.GetIPProperties().DnsAddresses;
                }
                catch (NetworkInformationException)
                {
                    return [];
                }
            })
            .Where(address => !IPAddress.IsLoopback(address) &&
                              !address.Equals(IPAddress.Any) &&
                              !address.Equals(IPAddress.IPv6Any) &&
                              !address.IsIPv6Multicast)
            .Distinct()
            .ToArray();

        if (candidates.Length == 0)
        {
            throw new InvalidOperationException(
                "No upstream DNS server was found. Specify one with --upstream IP:53.");
        }

        return new IPEndPoint(candidates[0], 53);
    }

    public static IReadOnlyList<DomainRule> LoadRules(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return [];
        }

        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        var rules = JsonSerializer.Deserialize<List<DomainRule>>(json, options)
            ?? throw new InvalidDataException("The rules file must contain a JSON array.");

        return rules.Select(rule =>
        {
            if (!Enum.IsDefined(rule.Action))
            {
                throw new InvalidDataException($"Unsupported action for rule '{rule.Domain}'.");
            }

            var normalized = DomainPolicyEvaluator.NormalizeDomain(rule.Domain);
            return rule with { Domain = normalized };
        }).ToArray();
    }
}
