#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project Support/LiveSupport.csproj

using Microsoft.Copilot;

if (!Azdo.IsConfigured)
{
    Console.Error.WriteLine("Set AZDO_ORG and AZDO_PROJECT, then run az login. See Demo/08_live/README.md.");
    return 2;
}
var reviewer = new CustomAgentConfig
{
    Name = "pr-reviewer", Description = "Triage my Azure DevOps pull requests.",
    Prompt = "Read both queues using your preloaded Azure CLI skill. Base recommendations on the returned votes and policies.",
    Skills = ["azdo-prs"], Tools = [Azdo.ReadQueue.Name]
};
await using var client = Live.Client();
await using var session = await client.CreateSessionAsync(new()
{
    Model = Live.Model, EnableConfigDiscovery = false,
    Agents = { Definitions = [reviewer], Selected = reviewer.Name },
    Skills = { Enabled = true, Directories = [Azdo.SkillsDirectory] },
    Tools = { Definitions = [Azdo.ReadQueue], AvailableTools = ["custom:read_pr_queue"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var tools = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));
var reply = await session.SendAndWaitAsync("Which active PRs need my review, and which of mine should I check for merge? Give links, blockers and next steps.",
    timeout: TimeSpan.FromMinutes(5));
Console.WriteLine(reply?.Data.Content ?? "Review queue unavailable: no response from the specialist.");
return reply is null ? 1 : 0;
