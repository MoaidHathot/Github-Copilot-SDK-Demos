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
    Tools = { AvailableTools = ["builtin:task", "builtin:sql", "builtin:read_agent", "builtin:list_agents"] },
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
        You lead code reviews. Delegate a full review to all three registered specialists.
        For a narrow question, delegate only to the matching specialist(s). Review only the supplied snippet.
        Combine their findings into a single report ranked by severity, removing duplicates.
        """ },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var started = session.On<SubagentStartedEvent>(e => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] START {e.Data.AgentDisplayName}"));
using var done = session.On<SubagentCompletedEvent>(e => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] DONE  {e.Data.AgentDisplayName}"));
using var messages = session.On<AssistantMessageEvent>(e =>
{
    if (e.AgentId is null && !string.IsNullOrWhiteSpace(e.Data.Content))
    {
        Console.WriteLine(e.Data.Content);
    }
});

string focus = args.Length == 0 ? "Give this a full code review." : string.Join(' ', args);
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
#pragma warning disable MCPSDK001 // Fleet RPC in SDK 2.0.4.
var fleet = await session.Rpc.Fleet.StartAsync($$"""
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
    """, wait: true, cancellationToken: timeout.Token);
#pragma warning restore MCPSDK001

// With wait: true, the RPC reports whether Fleet started after the review turn finishes.
Console.WriteLine($"[FLEET] Started={fleet.Started}");
return fleet.Started ? 0 : 1;

static CustomAgentConfig Specialist(string name, string displayName, string remit) =>
    new() { Name = name, DisplayName = displayName, Description = remit, Prompt = remit, Tools = [] };
