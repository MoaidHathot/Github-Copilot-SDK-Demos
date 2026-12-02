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
    EnableConfigDiscovery = false,
    Skills = { Enabled = true, Directories = [Path.GetFullPath("Demo/05_skills/skills")] },
    Tools = { AvailableTools = ["builtin:skill"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var trace = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));
var reply = await session.SendAndWaitAsync("Use the release-note skill. Change: users can now pause and resume the timer.");
Console.WriteLine(reply?.Data.Content);
