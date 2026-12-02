#:package Microsoft.Copilot.SDK@2.0.4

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
    Tools = new()
    {
        // AvailableTools = ["builtin:*"],
        // AvailableTools = ["mcp:*"],
        // AvailableTools = ["custom:get_stock"],
        AvailableTools = ["custom:*"],
        // ExcludedTools = ["custom:get_price"]
        Definitions =
        [
            AIFunctionFactory.Create(GetStock, "get_stock", "Get available product quantity"),
            AIFunctionFactory.Create(GetPrice, "get_price", "Get product unit price in USD"),
            AIFunctionFactory.Create(GetShippingCost, "get_shipping_cost", "Get shipping cost for a country")
        ]
    },
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    }
});

var response = await session.SendAndWaitAsync("""
    I want to buy three keyboards and two monitors.
    Do you have enough stock?
    How much will it cost including shipping to Israel?
    """);

Console.WriteLine(response?.Data.Content);

static int GetStock(string product)
{
    Console.WriteLine($"[TOOL] GetStock({product})");

    return product.ToLowerInvariant() switch
    {
        "keyboard" or "keyboards" => 17,
        "monitor" or "monitors" => 8,
        _ => 0
    };
}

static decimal GetPrice(string product)
{
    Console.WriteLine($"[TOOL] GetPrice({product})");

    return product.ToLowerInvariant() switch
    {
        "keyboard" or "keyboards" => 49.99m,
        "monitor" or "monitors" => 249.99m,
        _ => throw new ArgumentException("Unknown product")
    };
}

static decimal GetShippingCost(string country)
{
    Console.WriteLine($"[TOOL] GetShippingCost({country})");

    return country.ToLowerInvariant() switch
    {
        "israel" => 25m,
        "usa" => 10m,
        _ => 40m
    };
}

