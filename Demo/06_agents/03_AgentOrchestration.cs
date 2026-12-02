#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
const string change = "A timer can be paused and resumed. Paused time is not counted.";

// The app chooses the workers, runs them concurrently, then passes both results to the editor.
var notes = await Task.WhenAll(
    AskAgentAsync("copywriter", "You write customer-facing product copy.", $"Describe one user benefit of this shipped feature: {change}"),
    AskAgentAsync("tester", "You illustrate behavior with concrete numbers.", $"For this feature, give a worked example with running time, paused time, and the final display: {change}"));

var final = await AskAgentAsync("editor", "You edit release announcements for timer users.", $"""
    Write a two-sentence launch announcement: state the benefit and illustrate it with the example below.
    Copywriter: {notes[0]}
    Tester: {notes[1]}
    """);
Console.WriteLine(final);

async Task<string> AskAgentAsync(string name, string instructions, string input)
{
    var agent = new CustomAgentConfig { Name = name, Description = instructions, Prompt = instructions, Tools = [] };
    await using var session = await client.CreateSessionAsync(new()
    {
        Model = "auto",
        Agents = { Definitions = [agent], Selected = name },
        Tools = { AvailableTools = [] }
    });
    Console.WriteLine($"[AGENT] {name}");
    var reply = await session.SendAndWaitAsync(input);
    return reply?.Data.Content ?? throw new InvalidOperationException($"No answer from {name}.");
}
