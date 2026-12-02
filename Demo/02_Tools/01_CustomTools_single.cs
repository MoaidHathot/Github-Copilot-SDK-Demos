#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Extensions.AI;
using System.ComponentModel;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

var getStock = AIFunctionFactory.Create(GetStock, "get_stock", "Returns the available stock quantity for a product.");

await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = new()
    {
        Definitions = [getStock],
        AvailableTools = ["get_stock"]
    },
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    }
});

var response = await session.SendAndWaitAsync("How many keyboards do we currently have in stock?");

Console.WriteLine(response?.Data.Content);

static int GetStock([Description("The name of the product")] string product)
{
    Console.WriteLine($"[TOOL] GetStock({product})");

    return product.ToLowerInvariant() switch
    {
        "keyboard" or "keyboards" => 17,
        "mouse" or "mice" => 42,
        "monitor" or "monitors" => 0,
        _ => 0
    };
}
