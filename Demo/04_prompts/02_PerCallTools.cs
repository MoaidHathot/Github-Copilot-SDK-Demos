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

await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { Definitions = [stock], AvailableTools = ["custom:*"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});
using var trace = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));

var inventory = await session.SendAndWaitAsync("Use the inventory tool. How many keyboards are in stock?");
Console.WriteLine($"Stock: {inventory?.Data.Content}");

// Replace the custom tools. The stock tool is gone, but its result is still in the conversation.
#pragma warning disable MCPSDK001 // Live tool replacement in SDK 2.0.4.
await session.SetToolsAsync([price]);
#pragma warning restore MCPSDK001

var value = await session.SendAndWaitAsync("Look up the unit price. Using the stock count from your last answer, what is the total value in USD?");
Console.WriteLine($"Value: {value?.Data.Content}");
