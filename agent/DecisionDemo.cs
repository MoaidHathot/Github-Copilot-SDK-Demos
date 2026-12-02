using System.Collections;
using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

// decisions.ask is experimental in the pinned NuGet package.
#pragma warning disable MCPSDK001
public static class DecisionDemo
{
    const string DefaultCatalogId = "microsoft-decision-1";

    public static async Task<object> Run(bool listOnly, string issue, CancellationToken ct)
    {
        await using var client = new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.Empty,
            Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/runtime"), environment: DecisionEnvironment())
        });
        await client.StartAsync(ct);
        var catalog = (await client.Rpc.Models.ListAsync(ct)).DecisionModels;
        var ids = catalog?.Select(m => m.Id).ToArray() ?? [];
        if (listOnly)
        {
            return ids;
        }

        var model = Environment.GetEnvironmentVariable("WORKSHOP_DECISION_MODEL") ?? DefaultCatalogId;
        if (!ids.Contains(model, StringComparer.Ordinal))
        {
            throw new InvalidOperationException($"Decision model '{model}' is unavailable to this account. Advertised decision IDs: {string.Join(", ", ids)}. See the saved example in DECISIONS.md.");
        }

        var question = new DecisionQuestionChoice
        {
            Name = "queue",
            Instructions = "Which queue should review the reported issue?",
            Options = [new() { Value = "docs", Description = "Incorrect documentation or examples." },
                new() { Value = "product", Description = "Incorrect behavior in the shipped software." },
                new() { Value = "needs_info", Description = "Insufficient evidence to assign either queue." }]
        };
        #region decision-call
        var result = await client.Rpc.Decisions.AskAsync(new DecisionContextText { Text = issue },
            [question], model: model, timeoutMs: 30_000, cancellationToken: ct);
        #endregion
        var answer = result.Answers.Single();
        var queue = answer switch
        {
            DecisionAnswerChoice c when c.Name == "queue" && question.Options.Any(o => o.Value == c.Value) => c.Tied ? "manual_review" : c.Value,
            DecisionAnswerRefused r when r.Name == "queue" => "manual_review",
            _ => throw new InvalidDataException("Unexpected decision answer.")
        };
        return new
        {
            mode = "live",
            issue,
            requestedModel = model,
            result.Model,
            result.UpstreamModel,
            queue,
            result.LatencyMs,
            inputTokens = result.Usage?.InputTokens,
            outputTokens = result.Usage?.OutputTokens
        };
    }

    // Explicit runtime environments replace inheritance. Keep auth, PATH, AXII settings
    // and existing flags while opting this demo process into the experimental endpoint.
    static Dictionary<string, string> DecisionEnvironment()
    {
        var env = Environment.GetEnvironmentVariables().Cast<DictionaryEntry>().ToDictionary(
            e => (string)e.Key, e => (string)e.Value!, OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        const string flags = "COPILOT_CLI_ENABLED_FEATURE_FLAGS";
        env[flags] = string.Join(',', (env.GetValueOrDefault(flags) ?? "").Split(',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Append("DECISIONS_API").Distinct());
        return env;
    }
}
#pragma warning restore MCPSDK001
