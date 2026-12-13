#:package Microsoft.Copilot.SDK@2.0.4
#pragma warning disable MCPSDK001

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = new()
    {
        AvailableTools = []
    }
});

// Initialize the tool catalog.
await session.Rpc.Tools.InitializeAndValidateAsync();

// Retrieve the available tools.
var metadata = await session.Rpc.Tools.GetCurrentMetadataAsync();
var tools = metadata.Tools ?? [];

Console.WriteLine($"Built-in tools ({tools.Count()}):");
foreach (var tool in tools.OrderBy(t => t.Name))
{
    var summary = (tool.Description ?? "").Trim().Split(['.', '\r', '\n'], 2)[0];
    Console.WriteLine($"  {tool.Name,-24}  {summary}");
}
