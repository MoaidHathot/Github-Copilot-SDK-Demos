#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/07-sessions"))
});
var options = new CreateSessionOptions { Model = "auto", Tools = { AvailableTools = [] } };
await using var a = await client.CreateSessionAsync(options);
await using var b = await client.CreateSessionAsync(options);

string label = Guid.NewGuid().ToString("N")[..8];
await a.SendAndWaitAsync($"The release label for this conversation is {label}. Reply OK.");

// Same client and same question. Only A was given the label.
const string question = "What release label did I give you in this conversation? Reply with just the label, or UNKNOWN if none.";
var known = await a.SendAndWaitAsync(question);
var fresh = await b.SendAndWaitAsync(question);
Console.WriteLine($"A ({a.SessionId}): {known?.Data.Content} (expected {label})");
Console.WriteLine($"B ({b.SessionId}): {fresh?.Data.Content} (expected UNKNOWN)");
