#:package Microsoft.Copilot.SDK@2.0.4
#pragma warning disable MCPSDK001 // Host-provided skills in the pinned SDK.

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Skills = { Enabled = true, Provider = new HandoffSkills() },
    Tools = { AvailableTools = ["builtin:skill"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});
var reply = await session.SendAndWaitAsync("Use the handoff skill: design is complete; Jo will test the timer tomorrow.");
Console.WriteLine(reply?.Data.Content);

// The host supplies the catalog and the SKILL.md content on demand.
sealed class HandoffSkills : ISkillProvider
{
    public Task<IReadOnlyList<SkillProviderDescriptor>> ListSkillsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SkillProviderDescriptor>>([new() { Name = "handoff", Description = "Format a project handoff." }]);

    public Task<string?> ReadSkillAsync(string name, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[PROVIDER] Read {name}");
        return Task.FromResult<string?>(name == "handoff" ? """
            ---
            name: handoff
            description: Format a project handoff.
            ---
            Return two lines: `Done:` describes completed work; `Next:` names the owner and next action.
            """ : null);
    }
}
