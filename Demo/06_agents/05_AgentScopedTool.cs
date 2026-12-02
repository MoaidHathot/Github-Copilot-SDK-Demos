#:package Microsoft.Copilot.SDK@2.0.4

using System.Text.RegularExpressions;
using Microsoft.Copilot;
using Microsoft.Extensions.AI;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools =
    {
        AvailableTools = ["builtin:task", "custom:*"],
        Definitions = [AIFunctionFactory.Create(ScanCode, "scan_code", "Run the workshop credential scanner on C# source.")]
    },
    Agents =
    {
        IncludedBuiltInAgents = [],
        Default = new() { ExcludedTools = ["scan_code"] }, // Hidden from the parent, not from the session.
        Definitions =
        [
            new()
            {
                Name = "security", DisplayName = "Security Scanner Agent",
                Description = "Scans supplied source code for credential-handling issues.",
                Prompt = "Always call scan_code with the supplied source. Return the scanner's finding and rule ID.",
                Tools = ["scan_code"]
            }
        ]
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var agents = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[AGENT] {e.Data.AgentDisplayName}"));
using var tools = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));
var reply = await session.SendAndWaitAsync("""
    Delegate this snippet to the security specialist using task. Have it run the internal scanner
    and report its finding: var password = "demo-only";
    """, timeout: TimeSpan.FromMinutes(5));
Console.WriteLine(reply?.Data.Content);

static string ScanCode(string code)
{
    Console.WriteLine("[C#] Internal scanner invoked");
    return Regex.IsMatch(code, "\\bpassword\\s*=\\s*\"[^\"]+\"", RegexOptions.IgnoreCase)
        ? "SEC-904: Potential hardcoded credential. Load it from a secret store instead."
        : "No findings from the demo rule.";
}
