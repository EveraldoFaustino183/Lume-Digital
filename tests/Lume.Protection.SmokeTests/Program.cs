using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Lume.Protection.Core;
using Lume.Protection.Dns;

var tests = new (string Name, Func<Task> Run)[]
{
    ("domain policy", () => RunSync(TestDomainPolicy)),
    ("Protection Lock state machine", () => RunSync(TestProtectionLock)),
    ("DNS packet codec", () => RunSync(TestDnsPacketCodec)),
    ("DNS proxy UDP/TCP integration", TestDnsProxyAsync)
};

var passed = 0;
var failed = 0;
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS: {test.Name}");
        passed++;
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"FAIL: {test.Name}: {exception.Message}");
        failed++;
    }
}

Console.WriteLine($"Smoke tests: {passed} passed, {failed} failed.");
return failed == 0 ? 0 : 1;

static Task RunSync(Action action)
{
    action();
    return Task.CompletedTask;
}

static void TestDomainPolicy()
{
    var evaluator = new DomainPolicyEvaluator();
    var rules = new[]
    {
        new DomainRule("example.com", DomainRuleAction.Block),
        new DomainRule("safe.example.com", DomainRuleAction.Allow)
    };

    Require(evaluator.Evaluate("example.com", rules).Decision == DomainDecision.Block, "exact block rule");
    Require(evaluator.Evaluate("sub.example.com", rules).Decision == DomainDecision.Block, "block applies to subdomains");
    Require(evaluator.Evaluate("child.safe.example.com", rules).Decision == DomainDecision.Allow, "more specific allow rule wins");
    Require(evaluator.Evaluate("other.net", rules).Decision == DomainDecision.Allow, "unmatched domain is allowed");
    Require(evaluator.Evaluate("example.com", new[]
    {
        new DomainRule("example.com", DomainRuleAction.Allow),
        new DomainRule("example.com", DomainRuleAction.Block)
    }).Decision == DomainDecision.Block, "block wins equal-specificity conflict");
    Require(DomainPolicyEvaluator.NormalizeDomain("BÜCHER.example") == "xn--bcher-kva.example", "IDN normalization");
    RequireThrows<ArgumentException>(() => DomainPolicyEvaluator.NormalizeDomain("https://example.com"), "URL input rejection");
    RequireThrows<ArgumentException>(() => DomainPolicyEvaluator.NormalizeDomain("*.example.com"), "wildcard input rejection");
}

static void TestProtectionLock()
{
    RequireThrows<ArgumentOutOfRangeException>(
        () => new ProtectionLockCoordinator(TimeSpan.FromSeconds(-1)),
        "negative delay rejection");

    var clock = new ManualClock(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));
    var coordinator = new ProtectionLockCoordinator(TimeSpan.FromMinutes(5), clock);
    Require(coordinator.GetSnapshot().State == ProtectionLockState.Inactive, "initial inactive state");
    RequireThrows<InvalidOperationException>(() => coordinator.RequestPause(), "pause requires active lock");

    coordinator.Activate();
    var request = coordinator.RequestPause();
    Require(coordinator.GetSnapshot().State == ProtectionLockState.Waiting, "request enters waiting state");
    Require(coordinator.RequestPause().Id == request.Id, "duplicate request reuses pending request");
    Require(coordinator.ConfirmPause(request.Id) == ProtectionChangeResult.NotReady, "early confirmation rejected");

    clock.Advance(TimeSpan.FromMinutes(5));
    Require(coordinator.GetSnapshot().State == ProtectionLockState.ReadyToConfirm, "request becomes confirmable");
    Require(coordinator.ConfirmPause(request.Id) == ProtectionChangeResult.Applied, "confirmation applies after delay");
    Require(coordinator.GetSnapshot().State == ProtectionLockState.Inactive, "confirmed pause deactivates lock");
    Require(coordinator.ConfirmPause(request.Id) == ProtectionChangeResult.RequestNotFound, "request cannot be replayed");

    coordinator.Activate();
    var cancellable = coordinator.RequestPause();
    Require(coordinator.CancelRequest(cancellable.Id), "pending request can be cancelled");
    Require(!coordinator.CancelRequest(cancellable.Id), "cancelled request cannot be cancelled twice");
    Require(coordinator.GetSnapshot().State == ProtectionLockState.Active, "cancellation keeps lock active");
}

static void TestDnsPacketCodec()
{
    var query = BuildQuery("example.com", 0x1234);
    Require(DnsPacketCodec.TryReadQuestion(query, out var question), "valid question parses");
    Require(question is { Name: "example.com", Type: 1, Class: 1 }, "question fields are preserved");

    var blocked = DnsPacketCodec.CreateBlockedResponse(query);
    Require(ReadRcode(blocked) == 3, "blocked response is NXDOMAIN");
    Require((BinaryPrimitives.ReadUInt16BigEndian(blocked.AsSpan(2, 2)) & 0x8000) != 0, "error response has QR set");
    Require(BinaryPrimitives.ReadUInt16BigEndian(blocked.AsSpan(4, 2)) == 1, "valid question is retained in error response");
    Require(ReadRcode(DnsPacketCodec.CreateServerFailureResponse(query)) == 2, "server failure response is SERVFAIL");

    var malformed = BuildMalformedQuery(0x1235);
    Require(!DnsPacketCodec.TryReadQuestion(malformed, out _), "zero-question packet is rejected");
    Require(ReadRcode(DnsPacketCodec.CreateFormatErrorResponse(malformed)) == 1, "malformed packet receives FORMERR");
    Require(!DnsPacketCodec.TryReadQuestion(BuildCompressionLoopQuery(), out _), "compression loop is rejected");
}

static async Task TestDnsProxyAsync()
{
    using var upstream = new FakeDnsUpstream(IPAddress.Loopback);
    using var cancellation = new CancellationTokenSource();
    var upstreamTask = upstream.RunAsync(cancellation.Token);

    var listenEndpoint = new IPEndPoint(IPAddress.Loopback, FindAvailableLoopbackPort());
    var rules = new[]
    {
        new DomainRule("example.com", DomainRuleAction.Block),
        new DomainRule("allowed.example.com", DomainRuleAction.Allow)
    };
    RequireThrows<ArgumentException>(
        () => new DnsProxyServer(listenEndpoint, upstream.Endpoint, rules),
        "public proxy constructor rejects loopback upstream");
    var proxy = new DnsProxyServer(listenEndpoint, upstream.Endpoint, rules, allowLoopbackUpstreamForTesting: true);
    var originalConsoleOutput = Console.Out;
    Task proxyTask;
    try
    {
        Console.SetOut(TextWriter.Null);
        proxyTask = proxy.RunAsync(cancellation.Token);
    }
    finally
    {
        Console.SetOut(originalConsoleOutput);
    }

    try
    {
        await Task.Delay(100, cancellation.Token);

        var blockedUdp = await SendUdpQueryAsync(listenEndpoint, BuildQuery("sub.example.com", 0x2001));
        Require(ReadRcode(blockedUdp) == 3, "UDP blocked domain returns NXDOMAIN");
        Require(upstream.UdpRequestCount == 0, "blocked UDP query is not forwarded");

        var allowedUdp = await SendUdpQueryAsync(listenEndpoint, BuildQuery("allowed.example.com", 0x2002));
        Require(ReadRcode(allowedUdp) == 0, "UDP allow exception returns upstream response");
        Require(upstream.UdpRequestCount == 1, "allowed UDP query reaches local fake upstream");

        var malformedUdp = await SendUdpQueryAsync(listenEndpoint, BuildMalformedQuery(0x2003));
        Require(ReadRcode(malformedUdp) == 1, "malformed UDP query returns FORMERR");
        Require(upstream.UdpRequestCount == 1, "malformed UDP query is not forwarded");

        var timedOutUdp = await SendUdpQueryAsync(listenEndpoint, BuildQuery("slow.test", 0x2004), TimeSpan.FromSeconds(7));
        Require(ReadRcode(timedOutUdp) == 2, "upstream timeout returns SERVFAIL");
        Require(upstream.UdpRequestCount == 2, "slow UDP query reaches the fake upstream");

        var blockedTcp = await SendTcpQueryAsync(listenEndpoint, BuildQuery("example.com", 0x3001));
        Require(ReadRcode(blockedTcp) == 3, "TCP blocked domain returns NXDOMAIN");
        Require(upstream.TcpRequestCount == 0, "blocked TCP query is not forwarded");

        var allowedTcp = await SendTcpQueryAsync(listenEndpoint, BuildQuery("allowed.example.com", 0x3002));
        Require(ReadRcode(allowedTcp) == 0, "TCP allow exception returns upstream response");
        Require(upstream.TcpRequestCount == 1, "allowed TCP query reaches local fake upstream");

        var malformedTcp = await SendTcpQueryAsync(listenEndpoint, BuildMalformedQuery(0x3003));
        Require(ReadRcode(malformedTcp) == 1, "malformed TCP query returns FORMERR");
        Require(upstream.TcpRequestCount == 1, "malformed TCP query is not forwarded");
    }
    finally
    {
        cancellation.Cancel();
        upstream.Stop();
        await Task.WhenAll(proxyTask, upstreamTask).WaitAsync(TimeSpan.FromSeconds(3));
    }
}

static async Task<byte[]> SendUdpQueryAsync(
    IPEndPoint proxyEndpoint,
    byte[] query,
    TimeSpan? timeout = null)
{
    using var client = new UdpClient(AddressFamily.InterNetwork);
    using var cancellation = new CancellationTokenSource(timeout ?? TimeSpan.FromSeconds(3));
    await client.SendAsync(query, proxyEndpoint, cancellation.Token);
    var result = await client.ReceiveAsync(cancellation.Token);
    return result.Buffer;
}

static async Task<byte[]> SendTcpQueryAsync(IPEndPoint proxyEndpoint, byte[] query)
{
    using var client = new TcpClient(AddressFamily.InterNetwork);
    using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(3));
    await client.ConnectAsync(proxyEndpoint.Address, proxyEndpoint.Port, cancellation.Token);
    var stream = client.GetStream();
    var requestFrame = new byte[query.Length + sizeof(ushort)];
    BinaryPrimitives.WriteUInt16BigEndian(requestFrame.AsSpan(0, sizeof(ushort)), (ushort)query.Length);
    query.CopyTo(requestFrame.AsSpan(sizeof(ushort)));
    await stream.WriteAsync(requestFrame, cancellation.Token);

    var lengthBuffer = new byte[sizeof(ushort)];
    await stream.ReadExactlyAsync(lengthBuffer, cancellation.Token);
    var responseLength = BinaryPrimitives.ReadUInt16BigEndian(lengthBuffer);
    var response = new byte[responseLength];
    await stream.ReadExactlyAsync(response, cancellation.Token);
    return response;
}

static byte[] BuildQuery(string domain, ushort transactionId)
{
    using var packet = new MemoryStream();
    Span<byte> header = stackalloc byte[12];
    BinaryPrimitives.WriteUInt16BigEndian(header, transactionId);
    BinaryPrimitives.WriteUInt16BigEndian(header[2..], 0x0100);
    BinaryPrimitives.WriteUInt16BigEndian(header[4..], 1);
    packet.Write(header);

    foreach (var label in domain.Split('.'))
    {
        var bytes = Encoding.ASCII.GetBytes(label);
        packet.WriteByte((byte)bytes.Length);
        packet.Write(bytes);
    }

    packet.WriteByte(0);
    packet.Write([0, 1, 0, 1]); // A, IN
    return packet.ToArray();
}

static byte[] BuildMalformedQuery(ushort transactionId)
{
    var packet = new byte[12];
    BinaryPrimitives.WriteUInt16BigEndian(packet, transactionId);
    BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2), 0x0100);
    return packet;
}

static byte[] BuildCompressionLoopQuery()
{
    var packet = new byte[18];
    BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(4), 1);
    packet[12] = 0xC0;
    packet[13] = 0x0C;
    return packet;
}

static ushort ReadRcode(byte[] response) =>
    (ushort)(BinaryPrimitives.ReadUInt16BigEndian(response.AsSpan(2, 2)) & 0x000F);

static int FindAvailableLoopbackPort()
{
    var tcp = new TcpListener(IPAddress.Loopback, 0);
    tcp.Start();
    var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
    using var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, port));
    tcp.Stop();
    return port;
}

static void Require(bool condition, string label)
{
    if (!condition)
    {
        throw new InvalidOperationException(label);
    }
}

static void RequireThrows<TException>(Action action, string label) where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        return;
    }

    throw new InvalidOperationException(label);
}

sealed class ManualClock(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan amount) => _now += amount;
}

sealed class FakeDnsUpstream : IDisposable
{
    private readonly UdpClient _udp;
    private readonly TcpListener _tcp;
    private int _udpRequestCount;
    private int _tcpRequestCount;

    public FakeDnsUpstream(IPAddress address)
    {
        _tcp = new TcpListener(address, 0);
        _tcp.Start();
        var port = ((IPEndPoint)_tcp.LocalEndpoint).Port;
        _udp = new UdpClient(new IPEndPoint(address, port));
        Endpoint = new IPEndPoint(address, port);
    }

    public IPEndPoint Endpoint { get; }

    public int UdpRequestCount => Volatile.Read(ref _udpRequestCount);

    public int TcpRequestCount => Volatile.Read(ref _tcpRequestCount);

    public Task RunAsync(CancellationToken cancellationToken) =>
        Task.WhenAll(RunUdpAsync(cancellationToken), RunTcpAsync(cancellationToken));

    public void Stop()
    {
        _udp.Dispose();
        _tcp.Stop();
    }

    public void Dispose() => Stop();

    private async Task RunUdpAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var request = await _udp.ReceiveAsync(cancellationToken);
                Interlocked.Increment(ref _udpRequestCount);
                if (DnsPacketCodec.TryReadQuestion(request.Buffer, out var question) && question?.Name == "slow.test")
                {
                    continue;
                }

                var response = CreateSuccessfulResponse(request.Buffer);
                await _udp.SendAsync(response, request.RemoteEndPoint, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunTcpAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                using var client = await _tcp.AcceptTcpClientAsync(cancellationToken);
                var stream = client.GetStream();
                var lengthBuffer = new byte[sizeof(ushort)];
                await stream.ReadExactlyAsync(lengthBuffer, cancellationToken);
                var requestLength = BinaryPrimitives.ReadUInt16BigEndian(lengthBuffer);
                var request = new byte[requestLength];
                await stream.ReadExactlyAsync(request, cancellationToken);
                Interlocked.Increment(ref _tcpRequestCount);

                var response = CreateSuccessfulResponse(request);
                var responseFrame = new byte[response.Length + sizeof(ushort)];
                BinaryPrimitives.WriteUInt16BigEndian(responseFrame, (ushort)response.Length);
                response.CopyTo(responseFrame.AsSpan(sizeof(ushort)));
                await stream.WriteAsync(responseFrame, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (SocketException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private static byte[] CreateSuccessfulResponse(byte[] query)
    {
        var response = query.ToArray();
        response[2] |= 0x80;
        response[3] = (byte)((response[3] & 0xF0) | 0x80);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(6), 0);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(8), 0);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(10), 0);
        return response;
    }
}
