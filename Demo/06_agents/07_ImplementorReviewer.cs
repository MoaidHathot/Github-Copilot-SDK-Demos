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
    Tools = { AvailableTools = ["builtin:task"] },
    Agents =
    {
        IncludedBuiltInAgents = [],
        Definitions =
        [
            new() { Name = "implementor", Description = "Drafts and revises small C# methods.",
                Prompt = "Return a short C# solution. When given a review, address it in the revision.", Tools = [] },
            new() { Name = "reviewer", Description = "Reviews a supplied draft for edge cases.",
                Prompt = "Review the actual draft. Give one concrete boundary test and an actionable correction if needed.", Tools = [] }
        ]
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var started = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[START] {e.Data.AgentName}"));
using var done = session.On<SubagentCompletedEvent>(e => Console.WriteLine($"[DONE]  {e.Data.AgentName}"));

// One parent session relays the actual artifacts; the workers don't share each other's transcripts.
var draft = await RoundAsync("implementor", "Draft int Boxes(int items, int capacity): round up, allow zero items, reject negative items and non-positive capacity.");
var feedback = await RoundAsync("reviewer", $"Check this draft, including what happens for int.MaxValue items:\n{draft}");
await RoundAsync("implementor", $"Deliver the final method and a test addressing this review.\nDraft:\n{draft}\nReview:\n{feedback}");

async Task<string> RoundAsync(string worker, string assignment)
{
    var reply = await session.SendAndWaitAsync($"Use task to delegate the following to {worker}. " +
        $"Pass along the supplied material, wait, and relay the worker's answer verbatim.\n{assignment}",
        timeout: TimeSpan.FromMinutes(5));
    var answer = reply?.Data.Content ?? throw new InvalidOperationException($"No answer for the {worker} round.");
    Console.WriteLine(answer);
    return answer;
}
