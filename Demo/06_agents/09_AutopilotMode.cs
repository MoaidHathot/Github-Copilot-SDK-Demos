#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/autopilot"))
});
await using var session = await client.CreateSessionAsync(new() { Model = "auto", Tools = { AvailableTools = [] } });
using var changed = session.On<SessionModeChangedEvent>(e => Console.WriteLine($"[MODE] {e.Data.PreviousMode} -> {e.Data.NewMode}"));

// Set the session's interaction mode. No model turn or Fleet call is needed.
#pragma warning disable MCPSDK001 // Mode RPC in SDK 2.0.4.
await session.Rpc.Mode.SetAsync(SessionMode.Autopilot);
await session.Rpc.Mode.SetAsync(SessionMode.Interactive);
#pragma warning restore MCPSDK001
