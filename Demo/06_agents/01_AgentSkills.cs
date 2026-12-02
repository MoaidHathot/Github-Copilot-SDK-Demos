#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var writer = new CustomAgentConfig
{
    Name = "release-writer",
    Description = "Writes release notes using the team's format.",
    Prompt = "Write a release note from the supplied change. Follow your preloaded skill.",
    Skills = ["release-note"], // Resolved by name from the session's skill directories.
    Tools = []
};
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    EnableConfigDiscovery = false,
    Skills = { Enabled = true, Directories = [Path.GetFullPath("Demo/05_skills/skills")] },
    Agents = { Definitions = [writer], Selected = writer.Name },
    Tools = { AvailableTools = [] }
});

// The skill supplies the Changed:/Try it: format; it isn't in the user prompt.
var reply = await session.SendAndWaitAsync("Users can now pause their timer and resume it later.");
Console.WriteLine(reply?.Data.Content);
