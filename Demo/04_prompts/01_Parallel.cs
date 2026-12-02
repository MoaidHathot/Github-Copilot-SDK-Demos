#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

var options = new CreateSessionOptions { Model = "auto", Tools = { AvailableTools = [] } };

await using var copy = await client.CreateSessionAsync(options);
await using var qa = await client.CreateSessionAsync(options);

// Separate histories: neither turn has to wait for the other one's answer.
var replies = await Task.WhenAll(
    copy.SendAndWaitAsync("Write one headline for a timer that can pause and resume."),
    qa.SendAndWaitAsync("Give one acceptance test for a timer that can pause and resume."));

Console.WriteLine($"Headline: {replies[0]?.Data.Content}");
Console.WriteLine($"Test: {replies[1]?.Data.Content}");
