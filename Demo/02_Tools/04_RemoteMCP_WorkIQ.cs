#:package Microsoft.Copilot.SDK@2.0.4

using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Copilot;

const string serverName = "workiq-remote";

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(
        baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = new()
    {
        AvailableTools = ["mcp:*"]
    },
    Mcp = new()
    {
        Servers = new Dictionary<string, McpServerConfig>
        {
            [serverName] = new McpHttpServerConfig
            {
                Url = "https://workiq.svc.cloud.microsoft/mcp",
                OauthClientId = "ba081686-5d24-4bc6-a0d6-d034ecffed87",
                OauthPublicClient = true,
                Tools = ["*"]
            }
        }
    },
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    }
});

await ConnectWorkIqAsync(session, serverName);

session.On<ToolExecutionStartEvent>(evt =>
{
    Console.WriteLine($"[TOOL] {evt.Data.ToolName}");
});

var response = await session.SendAndWaitAsync($"""
    Use Work IQ to read my calendar for tomorrow, {DateTime.Today.AddDays(1):yyyy-MM-dd} ({TimeZoneInfo.Local.Id}).
    List my meetings in time order. If you cannot read the calendar, say so.
    """);

Console.WriteLine(response?.Data.Content);

#pragma warning disable MCPSDK001 // MCP lifecycle and OAuth RPCs in SDK 2.0.4.
static async Task ConnectWorkIqAsync(CopilotSession session, string name)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
    var ct = timeout.Token;
    bool loginStarted = false;
    try
    {
        while (true)
        {
            var servers = await session.Rpc.Mcp.ListAsync(ct);
            var server = servers.Servers.FirstOrDefault(s => s.Name == name)
                ?? throw new InvalidOperationException($"MCP server '{name}' is missing from this session.");
            if (server.Status == McpServerStatus.Connected)
            {
                var catalog = await session.Rpc.Mcp.ListToolsAsync(name, ct);
                if (catalog.Tools.Count == 0)
                {
                    throw new InvalidOperationException($"'{name}' connected but advertised no tools.");
                }
                Console.WriteLine($"[MCP] {name}: connected ({catalog.Tools.Count} tools)");
                return;
            }
            if (server.Status != McpServerStatus.Pending && server.Status != McpServerStatus.NeedsAuth)
            {
                throw new InvalidOperationException($"MCP server '{name}' is {server.Status}. {server.Error}");
            }
            if (server.Status == McpServerStatus.NeedsAuth && !loginStarted)
            {
                // The runtime handles the loopback callback and reconnects after sign-in.
                var login = await session.Rpc.Mcp.Oauth.LoginAsync(name, cancellationToken: ct);
                loginStarted = true;
                if (login.AuthorizationUrl is { } url)
                {
                    OpenSignInPage(url);
                }
            }
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }
    catch (OperationCanceledException) when (ct.IsCancellationRequested)
    {
        throw new TimeoutException("Work IQ did not connect within three minutes. Check sign-in and tenant consent, then run the demo again.");
    }
}
#pragma warning restore MCPSDK001

static void OpenSignInPage(string url)
{
    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException("Work IQ returned an invalid sign-in URL.");
    }

    try
    {
        using var browser = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        Console.WriteLine("Complete Microsoft 365 sign-in in your browser.");
    }
    catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
    {
        Console.Error.WriteLine($"Could not open the default browser. Sign in here:\n{uri.AbsoluteUri}");
    }
}
