#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

// First-time setup with Node.js/npm on PATH. The Work IQ CLI owns Microsoft 365 sign-in:
//   npx -y @microsoft/workiq@1.0.1 accept-eula
//   npx -y @microsoft/workiq@1.0.1 auth login
const string serverName = "workiq-local";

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
            [serverName] = new McpStdioServerConfig
            {
                Command = "npx",
                Args = ["-y", "@microsoft/workiq@1.0.1", "mcp"],
                Tools = ["*"]
            }
        }
    },
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    }
});


var response = await session.SendAndWaitAsync($"""
    Use Work IQ to read my calendar for tomorrow, {DateTime.Today.AddDays(1):yyyy-MM-dd} ({TimeZoneInfo.Local.Id}).
    List my meetings in time order. If you cannot read the calendar, say so.
    """);

Console.WriteLine(response?.Data.Content);
