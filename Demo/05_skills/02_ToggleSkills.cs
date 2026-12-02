#:package Microsoft.Copilot.SDK@2.0.4
#pragma warning disable MCPSDK001 // Session skill management RPCs.

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    EnableConfigDiscovery = false,
    Skills = { Enabled = true, Directories = [Path.GetFullPath("Demo/05_skills/skills")] },
    Tools = { AvailableTools = [] }
});

const string name = "release-note";
await ShowAsync("Initially");
await session.Rpc.Skills.DisableAsync(name);
await ShowAsync("After DisableAsync");
await session.Rpc.Skills.EnableAsync(name);
await ShowAsync("After EnableAsync");

async Task ShowAsync(string label)
{
    var catalog = await session.Rpc.Skills.ListAsync();
    Console.WriteLine($"{label}: {name} enabled = {catalog.Skills.Any(s => s.Name == name && s.Enabled)}");
}
