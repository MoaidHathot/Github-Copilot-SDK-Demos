#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/streaming"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Events = { Streaming = true },
    Tools = { AvailableTools = [] }
});

// Subscribe before sending: deltas arrive while SendAndWaitAsync is still running.
using var turn = session.On<AssistantTurnStartEvent>(_ => Console.Write("[turn started] Copilot: "));
using var chunks = session.On<AssistantMessageDeltaEvent>(e => Console.Write(e.Data.DeltaContent));
using var idle = session.On<SessionIdleEvent>(_ => Console.WriteLine("\n[session idle]"));

Console.WriteLine("asking");
await session.SendAndWaitAsync("Explain streaming to a new developer in three short sentences.");
