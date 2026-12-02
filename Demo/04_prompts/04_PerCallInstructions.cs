#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = [] },
    SystemMessage = new() { Mode = SystemMessageMode.Append, Content = "Use only the product facts supplied in this conversation." }
});

// The system instruction stays in force. Each user prompt specifies a different job for this turn.
var headline = await session.SendAndWaitAsync("As an editor, write a four-word headline. The timer now supports pausing and resuming.");
Console.WriteLine($"[Editor] {headline?.Data.Content}");

var test = await session.SendAndWaitAsync("Now act as a tester. Write one Given/When/Then test for that same change.");
Console.WriteLine($"[Tester] {test?.Data.Content}");
