#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

var options = new CreateSessionOptions
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL"),
    EnableConfigDiscovery = false
};
#region skill-directory
options.Skills.Enabled = true;
options.Skills.Directories = [Path.GetFullPath("kit/skills")];
options.Tools.AvailableTools = ["skill"];
#endregion
await using var client = new CopilotClient(new CopilotClientOptions
{
    Mode = CopilotClientMode.CodingAgent
});
await using var session = await client.CreateSessionAsync(options);
using var trace = session.On<ToolExecutionStartEvent>(e => Console.Error.WriteLine($"tool: {e.Data.ToolName}"));
var rows = await File.ReadAllTextAsync("kit/issue.json");
var reply = await session.SendAndWaitAsync($"Use the issue-triage skill on these public comments. Return the cited action.\n{rows}");
Console.WriteLine(reply?.Data.Content);
