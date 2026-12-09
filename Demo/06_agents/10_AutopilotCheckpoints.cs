#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Extensions.AI;

if (args is not ([] or ["--autopilot"])) { Console.Error.WriteLine("Use no arguments or -- --autopilot."); return 1; }
bool autopilot = args is ["--autopilot"];
string[] checks = ["headings", "captions", "links"];
int checkedCount = 0, permit = 0;
// Simulated review queue: one item becomes available per conversation turn, not per tool call.
var check = AIFunctionFactory.Create(() =>
{
    if (checkedCount == checks.Length) return "All checks are recorded.";
    if (Interlocked.Exchange(ref permit, 0) == 0) return "Checkpoint reached. More work is available on the next turn.";
    string item = checks[checkedCount++];
    Console.WriteLine($"[CHECK] {checkedCount}/{checks.Length} {item}");
    return $"Checked {item}; {checks.Length - checkedCount} remain.";
}, "check_next", "Perform one pending workshop check.");

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/autopilot"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto", Tools = { Definitions = [check], AvailableTools = ["custom:check_next", "builtin:task_complete"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});
using var turns = session.On<UserMessageEvent>(e =>
{
    Interlocked.Exchange(ref permit, 1);
    Console.WriteLine(e.Data.IsAutopilotContinuation == true ? "[TURN] Autopilot continuation" : "[TURN] User");
});
using var stop = session.On<SessionAutopilotStoppedEvent>(e => Console.WriteLine($"[AUTOPILOT STOP] {e.Data.Reason}"));
#pragma warning disable MCPSDK001
await session.Rpc.Mode.SetAsync(autopilot ? SessionMode.Autopilot : SessionMode.Interactive);
#pragma warning restore MCPSDK001

try
{
    var reply = await session.SendAndWaitAsync("""
        Complete all three workshop checks using check_next. Call it once this turn. If checks remain,
        end the turn with a short progress update; continue on the next turn. Do not mark the task
        complete until the tool confirms all three. Then report completion.
        """, timeout: TimeSpan.FromMinutes(2));
    Console.WriteLine(reply?.Data.Content);
}
catch (TimeoutException)
{
    using var grace = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    await session.AbortAsync(grace.Token);
    Console.Error.WriteLine("Stopped at the two-minute demo limit.");
}
Console.WriteLine($"[RESULT] {checkedCount}/{checks.Length} checks recorded by the tool.");
return checkedCount == checks.Length || !autopilot ? 0 : 1;
