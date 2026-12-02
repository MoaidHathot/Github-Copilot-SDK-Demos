#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.CodingAgent,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    EnableConfigDiscovery = false,
    Tools = { AvailableTools = ["task", "sql", "read_agent", "list_agents"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var workers = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[WORKER] {e.Data.AgentDisplayName}"));
using var messages = session.On<AssistantMessageEvent>(e =>
{
    if (e.AgentId is null && !string.IsNullOrWhiteSpace(e.Data.Content))
    {
        Console.WriteLine(e.Data.Content);
    }
});

// Fleet starts its own turn. Wait for the coordinator and its workers before disposing the session.
#pragma warning disable MCPSDK001 // Fleet RPC in SDK 2.0.4.
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
var fleet = await session.Rpc.Fleet.StartAsync("""
    Prepare a launch checklist for a timer that supports pause, resume, and reset.
    Dispatch two independent workers in parallel: one for accessibility checks, one for timer accuracy.
    Use the supplied feature description; no files are needed. Combine their findings into four checkboxes.
    """, wait: true, cancellationToken: timeout.Token);
if (!fleet.Started)
{
    Console.Error.WriteLine("Fleet did not start.");
}
#pragma warning restore MCPSDK001
