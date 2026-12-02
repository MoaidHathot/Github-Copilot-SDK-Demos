using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Copilot;

public record M365(Guid Tenant, Guid ClientId, string Audience)
{
    public static M365? FromEnvironment()
    {
        var audience = Environment.GetEnvironmentVariable("VSCODE_AUDIENCE");
        if (!Guid.TryParse(Environment.GetEnvironmentVariable("CORP_TENANT_ID"), out var tenant) ||
            !Guid.TryParse(Environment.GetEnvironmentVariable("VSCODE_CLIENT_ID"), out var client) ||
            string.IsNullOrWhiteSpace(audience))
        {
            Console.Error.WriteLine("Set CORP_TENANT_ID, VSCODE_CLIENT_ID (public client), and VSCODE_AUDIENCE for your Agent 365 connections. See Demo/08_live/README.md.");
            return null;
        }
        return new(tenant, client, audience);
    }

    // Both the short Orchestra tool names and the documented Agent 365 catalog names are in use.
    public McpHttpServerConfig Calendar() => Hosted("mcp_CalendarTools", "ListCalendarView", "ListEvents",
        "mcp_CalendarTools_graph_listCalendarView", "mcp_CalendarTools_graph_listEvents", "mcp_CalendarTools_graph_getEvent");
    public McpHttpServerConfig Mail() => Hosted("mcp_MailTools", "SearchMessagesQueryParameters", "GetMessage",
        "mcp_MailTools_graph_mail_searchMessages", "mcp_MailTools_graph_mail_getMessage");
    public McpHttpServerConfig Teams() => Hosted("mcp_TeamsServer", "ListChats", "ListChatMessages",
        "mcp_graph_chat_listChats", "mcp_graph_chat_listChatMessages");

    public static McpHttpServerConfig WorkIq() => new()
    {
        Url = "https://workiq.svc.cloud.microsoft/mcp",
        OauthClientId = "ba081686-5d24-4bc6-a0d6-d034ecffed87", // Same public client as 02_Tools/04_RemoteMCP_WorkIQ.cs.
        OauthPublicClient = true,
        Tools = ["ask", "retrieve"]
    };

    private McpHttpServerConfig Hosted(string server, params string[] reads) => new()
    {
        Url = $"https://agent365.svc.cloud.microsoft/agents/tenants/{Tenant}/servers/{server}",
        OauthClientId = ClientId.ToString(), OauthPublicClient = true,
        OauthScopes = [$"{Audience.TrimEnd('/')}/.default"], Tools = reads
    };

    // Sign in one server at a time. A failed source is a gap in the brief, not an empty result.
    public static async Task<List<string>> ConnectAsync(CopilotSession session, Dictionary<string, McpServerConfig> servers)
    {
        var unavailable = new List<string>();
        foreach (var (name, config) in servers)
        {
            try
            {
                await ConnectOneAsync(session, name, config);
            }
            catch (Exception ex)
            {
                unavailable.Add(name);
                Console.Error.WriteLine($"[MCP] {name} unavailable: {ex.Message}");
            }
        }
        return unavailable;
    }

#pragma warning disable MCPSDK001 // MCP lifecycle and browser OAuth in SDK 2.0.4.
    private static async Task ConnectOneAsync(CopilotSession session, string name, McpServerConfig config)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        var ct = timeout.Token;
        bool loginStarted = false;
        try
        {
            while (true)
            {
                var server = (await session.Rpc.Mcp.ListAsync(ct)).Servers.FirstOrDefault(s => s.Name == name)
                    ?? throw new InvalidOperationException("Server missing from session.");
                if (server.Status == McpServerStatus.Connected)
                {
                    var catalog = await session.Rpc.Mcp.ListToolsAsync(name, ct);
                    var reads = catalog.Tools.Select(t => t.Name).Intersect(config.Tools!).ToArray();
                    if (reads.Length == 0)
                    {
                        throw new InvalidOperationException("Connected, but none of the configured read tools are advertised.");
                    }
                    Console.WriteLine($"[MCP] {name}: {string.Join(", ", reads)}");
                    return;
                }
                if (server.Status != McpServerStatus.Pending && server.Status != McpServerStatus.NeedsAuth)
                {
                    throw new InvalidOperationException($"{server.Status}: {server.Error}");
                }
                if (server.Status == McpServerStatus.NeedsAuth && !loginStarted)
                {
                    var login = await session.Rpc.Mcp.Oauth.LoginAsync(name, cancellationToken: ct);
                    loginStarted = true;
                    if (login.AuthorizationUrl is { } url)
                    {
                        OpenSignIn(name, url);
                    }
                }
                await Task.Delay(TimeSpan.FromSeconds(1), ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw new TimeoutException("No connection after three minutes. Check browser sign-in and tenant consent.");
        }
    }
#pragma warning restore MCPSDK001

    private static void OpenSignIn(string name, string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Expected an HTTPS sign-in URL.");
        }
        try
        {
            Console.WriteLine($"[MCP] {name}: complete sign-in in your browser.");
            using var browser = Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or NotSupportedException)
        {
            Console.Error.WriteLine($"Open this sign-in URL: {uri.AbsoluteUri}");
        }
    }
}
