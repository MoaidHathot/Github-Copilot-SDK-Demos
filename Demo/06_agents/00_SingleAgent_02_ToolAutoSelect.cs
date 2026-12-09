#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var editor = new CustomAgentConfig
{
    Name = "headline-editor",
    Description = "Writes product headlines.",
    Prompt = "Respond with a single headline of no more than six words. Always finish with '!!!'",
    Tools = []
};
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = ["builtin:task"] },
    Agents = { Definitions = [editor], IncludedBuiltInAgents = [] },
    SystemMessage = new()
    {
        Mode = SystemMessageMode.Append,
        Content = "When a specialist's description matches the request, delegate with task and return its answer verbatim. Otherwise answer directly."
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

// The parent stays active. These events show whether it actually called a specialist.
using var started = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[START] {e.Data.AgentName}"));
using var completed = session.On<SubagentCompletedEvent>(e => Console.WriteLine($"[DONE] {e.Data.AgentName}"));
string prompt = args.Length == 0 ? "Write a product headline for this update: The timer now pauses and resumes." : string.Join(' ', args);
var reply = await session.SendAndWaitAsync(prompt);
Console.WriteLine(reply?.Data.Content);
