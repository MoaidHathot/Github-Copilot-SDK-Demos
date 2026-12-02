#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Extensions.AI;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

// Optionally pass the inventory and pricing model IDs (in that order) after `--`.
var available = (await client.ListModelsAsync())
    .Where(m => m.Id is not ("auto" or "fusion") && m.Policy?.State.Value != "disabled" && m.Capabilities.Supports?.ToolCalls != false)
    .Select(m => m.Id).Distinct().ToArray();
var models = args.Length == 0 ? available.Take(2).ToArray() : args;
if (models.Length != 2 || models[0] == models[1] || !models.All(available.Contains))
{
    Console.Error.WriteLine($"This demo needs two different available models. Choose from: {string.Join(", ", available)}");
    return 1;
}

var stock = AIFunctionFactory.Create(() => 17, "keyboard_stock", "Look up the number of keyboards in stock.");
var price = AIFunctionFactory.Create(() => 49, "keyboard_price", "Look up the unit price of a keyboard in USD.");
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto", // The coordinator's model. Each specialist selects its own below.
    Tools = { Definitions = [stock, price], AvailableTools = ["builtin:task", "custom:*"] },
    Agents =
    {
        IncludedBuiltInAgents = [],
        Default = new() { ExcludedTools = [stock.Name, price.Name] },
        Definitions =
        [
            new()
            {
                Name = "inventory", Description = "Looks up warehouse quantities.",
                Prompt = "Call keyboard_stock and return the quantity.",
                Model = models[0], ModelPolicy = AgentModelPolicy.Required,
                Tools = [stock.Name]
            },
            new()
            {
                Name = "pricing", Description = "Looks up catalog prices.",
                Prompt = "Call keyboard_price and return the unit price in USD.",
                Model = models[1], ModelPolicy = AgentModelPolicy.Required,
                Tools = [price.Name]
            }
        ]
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

Console.WriteLine($"[CONFIG] inventory: {models[0]} / {stock.Name}; pricing: {models[1]} / {price.Name}");
var workerNames = new Dictionary<string, string>();
using var starts = session.On<SubagentStartedEvent>(e =>
{
    if (e.AgentId is { } id)
    {
        workerNames[id] = e.Data.AgentName;
    }
    Console.WriteLine($"[START] {e.Data.AgentName}");
});
using var tools = session.On<ToolExecutionStartEvent>(e =>
{
    var owner = e.AgentId is { } id ? workerNames.GetValueOrDefault(id, id) : "coordinator";
    Console.WriteLine($"[TOOL] {owner}: {e.Data.ToolName}");
});
using var done = session.On<SubagentCompletedEvent>(e => Console.WriteLine(
    $"[DONE] {e.Data.AgentName}: first dispatched model = {e.Data.FirstDispatchedModel ?? "not reported"}"));

var reply = await session.SendAndWaitAsync("""
    Use task to delegate two lookups: ask inventory for keyboard stock and pricing for the unit price.
    Use each specialist's configured model. Wait for both results, then show quantity × price = total value in USD.
    """, timeout: TimeSpan.FromMinutes(5));
Console.WriteLine(reply?.Data.Content);
return 0;
