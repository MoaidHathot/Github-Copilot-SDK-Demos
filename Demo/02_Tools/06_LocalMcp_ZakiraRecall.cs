#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

// One-time setup: dotnet tool install --global Zakira.Recall --version 0.6.1
// The SDK starts `recall mcp` on PATH and communicates over stdio.
const string serverName = "zakira-recall";
bool providersOnly = args is ["--providers"];
string tool = providersOnly ? "web_list_providers" : "web_fetch";

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = [$"mcp:{serverName}-{tool}"] },
    Mcp =
    {
        Servers = new Dictionary<string, McpServerConfig>
        {
            [serverName] = new McpStdioServerConfig { Command = "recall", Args = ["mcp"], Tools = [tool] }
        }
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var trace = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));
var prompt = providersOnly
    ? "Use Zakira.Recall's web_list_providers. List the registered search providers and one capability of each."
    : """
      Use Zakira.Recall's web_fetch to read https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps.
      From that page, explain how to add a NuGet package to a file-based app. Include one example and the source URL.
      If the page could not be fetched, report the error instead of guessing.
      """;
var reply = await session.SendAndWaitAsync(prompt, timeout: TimeSpan.FromMinutes(2));
Console.WriteLine(reply?.Data.Content);
