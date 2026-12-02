#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var available = (await client.ListModelsAsync())
    .Where(m => m.Id != "auto" && m.Policy?.State.Value != "disabled")
    .Select(m => m.Id).Distinct().ToArray();

// Optionally pass two IDs after `--`. Otherwise use two models from this account's catalog.
var models = args.Length == 0 ? available.Take(2).ToArray() : args;
if (models.Length != 2 || models[0] == models[1] || !models.All(available.Contains))
{
    Console.Error.WriteLine($"Choose two different available models: {string.Join(", ", available)}");
    return;
}

await using var session = await client.CreateSessionAsync(new()
{
    Model = models[0],
    Tools = { AvailableTools = [] }
});
var draft = await session.SendAndWaitAsync("Explain a paused timer to a five-year-old in one sentence. Use an analogy.");
Console.WriteLine($"Draft [{models[0]}]: {draft?.Data.Content}");

// The second model receives the conversation history, including the first model's analogy.
await session.SetModelAsync(models[1]);
var revision = await session.SendAndWaitAsync("Keep the same analogy, but shorten your explanation to eight words or fewer.");
Console.WriteLine($"Revision [{models[1]}]: {revision?.Data.Content}");
