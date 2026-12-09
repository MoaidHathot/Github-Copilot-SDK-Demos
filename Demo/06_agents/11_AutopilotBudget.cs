#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

if (args is not ([] or ["0"] or ["1"]))
{
    Console.Error.WriteLine("Pass 0 or 1 after -- to set the continuation budget.");
    return 1;
}
int budget = args is ["0"] ? 0 : 1;
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/autopilot"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto", Tools = { AvailableTools = ["builtin:task_complete"] },
#pragma warning disable MCPSDK001 // Autopilot continuation policy in SDK 2.0.4.
    Execution = { Autopilot = new() { MaxContinues = budget } }
#pragma warning restore MCPSDK001
});
using var turns = session.On<UserMessageEvent>(e => Console.WriteLine(e.Data.IsAutopilotContinuation == true ? "[CONTINUATION]" : "[USER]"));
using var messages = session.On<AssistantMessageEvent>(e =>
{
    if (!string.IsNullOrWhiteSpace(e.Data.Content)) Console.WriteLine(e.Data.Content);
});
using var complete = session.On<SessionTaskCompleteEvent>(e => Console.WriteLine($"[COMPLETE] {e.Data.Summary}"));
using var stopped = session.On<SessionAutopilotStoppedEvent>(e => Console.WriteLine($"[STOP] {e.Data.Reason}"));
#pragma warning disable MCPSDK001
await session.Rpc.Mode.SetAsync(SessionMode.Autopilot);
#pragma warning restore MCPSDK001

Console.WriteLine($"[BUDGET] {budget} automatic continuations after the user turn");
await session.SendAndWaitAsync("""
    Prepare a workshop invitation in two passes. On this first turn, give only a draft title and end the turn.
    On the next turn, add the invitation sentence and mark the task complete.
    """, timeout: TimeSpan.FromMinutes(2));
return 0;
