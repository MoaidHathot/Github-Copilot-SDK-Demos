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
string request = args.Length == 0 ? "The install guide still tells users to install the retired package." : string.Join(' ', args);
var question = new DecisionQuestionChoice
{
    Name = "queue",
    Instructions = "Which queue should handle the reported issue?",
    Options = [new() { Value = "docs", Description = "Incorrect documentation or examples." },
               new() { Value = "product", Description = "Incorrect software behavior." },
               new() { Value = "needs_info", Description = "Not enough information to route." }]
};
var result = await client.Rpc.Decisions.AskAsync(new DecisionContextText { Text = request }, [question], model: model,
    timeoutMs: 30_000, cancellationToken: deadline.Token);
// Application routing: never silently take the first option in a tie or turn a refusal into a queue.
string route = result.Answers.Single() switch
{
    DecisionAnswerChoice c when !c.Tied && question.Options.Any(o => o.Value == c.Value) => c.Value,
    _ => "manual_review"
};
Console.WriteLine($"Queue: {route}\nModel: {result.Model} (upstream: {result.UpstreamModel ?? "not reported"})");
#pragma warning restore MCPSDK001
return 0;
