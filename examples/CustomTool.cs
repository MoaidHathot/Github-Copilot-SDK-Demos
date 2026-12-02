#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.ComponentModel;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;
using Microsoft.Extensions.AI;

bool deny = args.Contains("--deny");
int executions = 0;
var options = new CreateSessionOptions
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL"),
    EnableConfigDiscovery = false
};
#region custom-tool
var lookup = CopilotTool.DefineTool(([Description("Issue label")] string label) =>
{
    executions++;
    return label == "needs-repro" ? "Waiting for a minimal failing example." : "Unknown label.";
}, factoryOptions: new AIFunctionFactoryOptions { Name = "lookup_label" });
options.Tools.Definitions = [lookup];
options.Tools.AvailableTools = ["lookup_label"];
#endregion
options.SystemMessage = new SystemMessageConfig
{
    Mode = SystemMessageMode.Append,
    Content = "Use the tool as the source for team terminology. If unavailable, say so."
};
#pragma warning disable MCPSDK001 // Permission decisions are marked experimental in this release.
#region permission
options.Permissions.OnRequest = (request, _) =>
{
    bool allow = !deny && request.ManagedApprovalRequired != true &&
        request is PermissionRequestCustomTool { ToolName: "lookup_label" };
    Console.Error.WriteLine($"Permission: {(allow ? "approve once" : "reject")}");
    return Task.FromResult(allow
        ? PermissionDecision.ApproveOnce()
        : PermissionDecision.Reject("Lookup not permitted."));
};
#endregion
#pragma warning restore MCPSDK001
await using var client = new CopilotClient(new CopilotClientOptions
{
    Mode = CopilotClientMode.CodingAgent
});
await using var session = await client.CreateSessionAsync(options);
var reply = await session.SendAndWaitAsync("Look up needs-repro with lookup_label and give its definition in one sentence.");
Console.WriteLine(reply?.Data.Content);
Console.WriteLine($"C# handler executions: {executions}");
return deny ? (executions == 0 ? 0 : 1) : (executions > 0 ? 0 : 1);
