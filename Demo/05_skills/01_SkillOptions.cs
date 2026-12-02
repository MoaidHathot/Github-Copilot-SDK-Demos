#:package Microsoft.Copilot.SDK@2.0.4
#pragma warning disable MCPSDK001 // Skill inventory RPC in the pinned SDK.

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

await ShowAsync("Both local skills", enabled: true, disabled: []);
await ShowAsync("Only release-note", enabled: true, disabled: ["acceptance-check"]);
await ShowAsync("Skills off", enabled: false, disabled: []);

async Task ShowAsync(string label, bool enabled, string[] disabled)
{
    await using var session = await client.CreateSessionAsync(new()
    {
        EnableConfigDiscovery = false,
        Skills =
        {
            Enabled = enabled,
            Directories = [Path.GetFullPath("Demo/05_skills/skills")],
            IncludedBuiltinSkills = [],
            DisabledSkills = disabled
        },
        Tools = { AvailableTools = [] } // Inspect the catalog without a model call.
    });
    var catalog = await session.Rpc.Skills.ListAsync();
    var active = catalog.Skills.Where(s => s.Enabled).Select(s => s.Name).Order();
    Console.WriteLine($"{label}: {string.Join(", ", active.DefaultIfEmpty("(none)"))}");
}
