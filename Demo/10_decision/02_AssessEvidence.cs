#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

const string flag = "COPILOT_CLI_ENABLED_FEATURE_FLAGS";
var flags = (Environment.GetEnvironmentVariable(flag) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
Environment.SetEnvironmentVariable(flag, string.Join(',', flags.Append("DECISIONS_API").Distinct()));
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/10-decision"))
});
using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
await client.StartAsync(deadline.Token);
#pragma warning disable MCPSDK001
var ids = (await client.Rpc.Models.ListAsync(deadline.Token)).DecisionModels?.Select(m => m.Id).ToArray() ?? [];
var model = Environment.GetEnvironmentVariable("WORKSHOP_DECISION_MODEL") ?? ids.FirstOrDefault();
if (model is null || !ids.Contains(model))
{
    Console.Error.WriteLine($"No matching decision model. Advertised IDs: {string.Join(", ", ids)}");
    return 1;
}
string evidence = args.Length == 0 ? "Mina owns Friday's launch. The required release approval was explicitly denied." : string.Join(' ', args);
// Ask two different questions over exactly the same evidence in one RPC.
var result = await client.Rpc.Decisions.AskAsync(new DecisionContextText { Text = evidence },
    [new DecisionQuestionBoolean { Name = "owner", Instructions = "Does the evidence explicitly name the launch owner?" },
     new DecisionQuestionScore { Name = "readiness", Instructions = "Rate launch readiness using only the supplied evidence.",
        Levels = [new() { Label = "blocked", Description = "A required prerequisite is outstanding or denied." },
                  new() { Label = "unknown", Description = "Readiness is not established." },
                  new() { Label = "ready", Description = "All required launch criteria were verified." }] }],
    model: model, timeoutMs: 30_000, cancellationToken: deadline.Token);
foreach (var answer in result.Answers)
{
    Console.WriteLine(answer switch
    {
        DecisionAnswerBoolean b => $"{b.Name}: P(yes) = {b.Probability:P0}",
        DecisionAnswerScore s => $"{s.Name}: {s.Level} (expected level position: {s.Score:F2} on 0–2)",
        DecisionAnswerRefused r => $"{r.Name}: refused; review manually",
        _ => throw new InvalidDataException("Unexpected decision answer type.")
    });
}
Console.WriteLine($"{result.Model} · {result.LatencyMs} ms");
#pragma warning restore MCPSDK001
return 0;
