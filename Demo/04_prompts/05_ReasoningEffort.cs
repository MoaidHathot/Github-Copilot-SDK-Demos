#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var model = (await client.ListModelsAsync()).FirstOrDefault(m =>
    m.Id != "auto" && m.Policy?.State.Value != "disabled" && m.Capabilities.Supports?.ReasoningEffort != false &&
    m.SupportedReasoningEfforts is { Count: >= 2 });
if (model is null)
{
    Console.WriteLine("This account has no model advertising two reasoning effort levels.");
    return;
}

var efforts = model.SupportedReasoningEfforts!;
await using var session = await client.CreateSessionAsync(new()
{
    Model = model.Id,
    Inference = { ReasoningEffort = efforts[0] },
    Tools = { AvailableTools = [] }
});
var reading = await session.SendAndWaitAsync("A timer starts at zero, runs 8 minutes, pauses 3, then runs at half speed for 6. How many minutes does it display?");
Console.WriteLine($"[{model.Id}, effort={efforts[0]}] {reading?.Data.Content}");

// Keep the model and its history; change only the reasoning effort for the follow-up.
await session.SetModelAsync(model.Id, reasoningEffort: efforts[1]);
var updated = await session.SendAndWaitAsync("It now runs four more real minutes at half speed. Use the previous reading and give the new reading with one equation.");
Console.WriteLine($"[{model.Id}, effort={efforts[1]}] {updated?.Data.Content}");
