#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Extensions.AI;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var stock = AIFunctionFactory.Create(() => 17, "keyboard_stock", "Number of keyboards in stock");
var price = AIFunctionFactory.Create(() => 49, "keyboard_price", "Price of a keyboard in USD");

// Tool-call batching is a session-level provider hint. Pass --no-batching to compare runs.
bool allowBatch = !args.Contains("--no-batching");
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Inference = { AllowMultipleToolCalls = allowBatch },
    Execution = { MaxToolTurns = 1 },
    Tools = { Definitions = [stock, price], AvailableTools = ["custom:*"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});
Console.WriteLine($"AllowMultipleToolCalls = {allowBatch}");
using var trace = session.On<AssistantMessageEvent>(e =>
{
    if (e.Data.ToolRequests is { Length: > 0 } calls)
    {
        Console.WriteLine($"  Tool calls in this model response: {calls.Length}");
    }
});

// Give just this request enough model steps to look up both facts and report them.
var lookup = await session.SendAndWaitAsync(new MessageOptions
{
    Prompt = "Look up both keyboard stock and unit price. Report the two numbers.",
    MaxToolTurns = 4
});
Console.WriteLine($"Lookup: {lookup?.Data.Content}");

// Back to the session default of one model step. The two numbers are already in history.
var total = await session.SendAndWaitAsync("Using the numbers you just looked up, give the total inventory value in USD without another lookup.");
Console.WriteLine($"Total: {total?.Data.Content}");
