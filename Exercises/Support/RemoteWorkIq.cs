using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Copilot;

public static class RemoteWorkIq
{
    public const string Name = "workiq-remote";

#pragma warning disable MCPSDK001 // MCP lifecycle and OAuth RPCs in SDK 2.0.4.
    public static async Task ConnectAsync(CopilotSession session)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = timeout.Token;
        bool loginStarted = false;
        try
        {
            while (true)
            {
                var servers = await session.Rpc.Mcp.ListAsync(ct);
                var server = servers.Servers.FirstOrDefault(s => s.Name == Name)
                    ?? throw new InvalidOperationException($"MCP server '{Name}' is missing from this session.");
                if (server.Status == McpServerStatus.Connected)
                {
                    var catalog = await session.Rpc.Mcp.ListToolsAsync(Name, ct);
                    if (catalog.Tools.Count == 0)
                    {
                        throw new InvalidOperationException($"'{Name}' connected but advertised no tools.");
                    }
                    return;
                }
                if (server.Status != McpServerStatus.Pending && server.Status != McpServerStatus.NeedsAuth)
                {
                    throw new InvalidOperationException($"MCP server '{Name}' is {server.Status}. {server.Error}");
                }
                if (server.Status == McpServerStatus.NeedsAuth && !loginStarted)
                {
                    var login = await session.Rpc.Mcp.Oauth.LoginAsync(Name, cancellationToken: ct);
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
            throw new TimeoutException("Work IQ did not connect within three minutes. Check sign-in and tenant consent, then run the exercise again.");
        }
    }
#pragma warning restore MCPSDK001

    private static void OpenSignInPage(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Work IQ returned an invalid sign-in URL.");
        }

        try
        {
            using var browser = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
            Console.Error.WriteLine("Complete Microsoft 365 sign-in in your browser.");
        }
        catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
        {
            Console.Error.WriteLine($"Could not open the default browser. Sign in here:\n{uri.AbsoluteUri}");
        }
    }
}
