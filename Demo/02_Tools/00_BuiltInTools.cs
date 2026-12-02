#:package Microsoft.Copilot.SDK@2.0.4
#pragma warning disable MCPSDK001

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.CodingAgent
});

await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto"
});

// Initialize the tool catalog.
await session.Rpc.Tools.InitializeAndValidateAsync();

// Retrieve the available tools.
var metadata = await session.Rpc.Tools.GetCurrentMetadataAsync();

foreach (var tool in metadata.Tools.OrderBy(t => t.Name))
{
    Console.WriteLine($"{tool.Name}");
    Console.WriteLine($"  {tool.Description}");
    Console.WriteLine();
}

Console.WriteLine($"Total tools: {metadata.Tools.Count()}");
