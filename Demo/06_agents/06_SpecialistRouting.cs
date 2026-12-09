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
    Tools = { AvailableTools = ["builtin:task"] },
    Agents =
    {
        IncludedBuiltInAgents = [],
        Definitions =
        [
            Specialist("security", "Security Engineer", "Review credential handling. Give a risk, severity and mitigation."),
            Specialist("performance", "Performance Engineer", "Find repeated work, excess I/O and avoidable allocations. Suggest a fix."),
            Specialist("maintainability", "Software Architect", "Review naming, readability and separation of responsibilities.")
        ]
    },
    SystemMessage = new() { Mode = SystemMessageMode.Append, Content = """
        You lead code reviews. Use task to delegate the supplied code to the specialists relevant to the requested focus.
        For a full review, delegate to all three. For a narrow question, delegate only to the matching specialist(s).
        Wait for their findings, remove duplicates, and return a single report ranked by severity.
        """ },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var started = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] START {e.Data.AgentDisplayName}"));
using var done = session.On<SubagentCompletedEvent>(e => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DONE  {e.Data.AgentDisplayName}"));

// Changing the user prompt changes the routing, not the agent definitions.
string focus = args.Length == 0 ? "Give this a full code review." : string.Join(' ', args);

var reply = await session.SendAndWaitAsync($$"""
    {{focus}}

    void Process(IEnumerable<Customer> customers)
    {
        var password = "demo-only";
        foreach (var c in customers)
        {
            var x = store.LoadAllOrders(password);
            Console.WriteLine(x.Count(order => order.CustomerId == c.Id));
        }
    }
    """, timeout: TimeSpan.FromMinutes(5));
Console.WriteLine(reply?.Data.Content);

static CustomAgentConfig Specialist(string name, string displayName, string remit) =>
    new() { Name = name, DisplayName = displayName, Description = remit, Prompt = remit, Tools = [] };
