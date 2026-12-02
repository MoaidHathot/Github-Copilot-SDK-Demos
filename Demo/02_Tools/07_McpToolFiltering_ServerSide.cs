#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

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
            ["microsoft-learn"] = new McpHttpServerConfig
            {
                Url = "https://learn.microsoft.com/api/mcp",
                // Tools = ["*"]
                Tools = ["microsoft_docs_search"]
            }
        }
    },
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    }
});

session.On<ToolExecutionStartEvent>(evt =>
{
    Console.WriteLine($"[TOOL] {evt.Data.ToolName}");
});

var response = await session.SendAndWaitAsync("""
    Search the official Microsoft documentation
    for file-based applications in .NET 11.

    Explain how to reference NuGet packages
    and provide links to your sources.
    """);

Console.WriteLine(response?.Data.Content);

