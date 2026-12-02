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
    Tools = { AvailableTools = [] }
});

var draft = await session.SendAndWaitAsync("Our timer can now pause and resume. Write a one-sentence release note.");
Console.WriteLine($"Draft: {draft?.Data.Content}");

// Same session: the second turn can refer to the first answer.
var headline = await session.SendAndWaitAsync("Rewrite your previous note as a headline of at most six words.");
Console.WriteLine($"Headline: {headline?.Data.Content}");
