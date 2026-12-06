using System.Net;
using System.Net.Sockets;
using Lume.Protection.Dns;

try
{
    var arguments = ParseArguments(args);
    var listenEndpoint = ParseEndpoint(arguments.GetValueOrDefault("listen") ?? "127.0.0.1:53", "listen");
    var upstreamEndpoint = arguments.TryGetValue("upstream", out var upstreamText)
        ? ParseEndpoint(upstreamText, "upstream")
        : DnsProxyServer.DiscoverConfiguredUpstream();
    var rules = DnsProxyServer.LoadRules(arguments.GetValueOrDefault("rules"));

    using var cancellation = new CancellationTokenSource();
    Console.CancelKeyPress += (_, eventArgs) =>
    {
        eventArgs.Cancel = true;
        cancellation.Cancel();
    };

    var server = new DnsProxyServer(listenEndpoint, upstreamEndpoint, rules);
    await server.RunAsync(cancellation.Token);
}
catch (Exception exception) when (exception is ArgumentException or IOException or InvalidOperationException or SocketException or UnauthorizedAccessException or System.Text.Json.JsonException)
{
    Console.Error.WriteLine(exception.Message);
    Environment.ExitCode = 1;
}

static Dictionary<string, string> ParseArguments(string[] arguments)
{
    var parsed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var index = 0; index < arguments.Length; index++)
    {
        if (arguments[index] is not ("--listen" or "--upstream" or "--rules") || index + 1 >= arguments.Length)
        {
            throw new ArgumentException("Usage: Lume.Protection.Dns [--listen 127.0.0.1:53] [--upstream IP:53] [--rules path.json]");
        }

        parsed[arguments[index][2..]] = arguments[++index];
    }

    return parsed;
}

static IPEndPoint ParseEndpoint(string value, string argumentName)
{
    if (!IPEndPoint.TryParse(value, out var endpoint) || endpoint is null || endpoint.Port is < 1 or > 65535)
    {
        throw new ArgumentException($"--{argumentName} must be an IP:port endpoint.");
    }

    return endpoint;
}
