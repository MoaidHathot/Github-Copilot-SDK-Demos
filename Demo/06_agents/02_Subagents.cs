#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var reviewer = new CustomAgentConfig
{
    Name = "accessibility-reviewer",
    Description = "Reviews button labels for clarity without visual context.",
    Prompt = "Identify one ambiguity and suggest a replacement label. Be specific.",
    Tools = []
};
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Agents = { Definitions = [reviewer], IncludedBuiltInAgents = [] },
    Tools = { AvailableTools = ["builtin:task"] }, // Parent can delegate; reviewer needs no tools.
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var started = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[START] {e.Data.AgentName}"));
using var completed = session.On<SubagentCompletedEvent>(e => Console.WriteLine($"[DONE] {e.Data.AgentName}"));
var reply = await session.SendAndWaitAsync("""
    Use the task tool to delegate this question to accessibility-reviewer and wait for its answer:
    Our paused timer shows a button labeled 'Go'. What should it say instead? Return the review.
    """);
Console.WriteLine(reply?.Data.Content);
