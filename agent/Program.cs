using System.Text.Json;
using Microsoft.Copilot;

var mode = args.ElementAtOrDefault(0) ?? "help";
var option = args.ElementAtOrDefault(1);
var seconds = int.TryParse(Environment.GetEnvironmentVariable("AXII_DEADLINE_SEC"), out var limit) ? Math.Clamp(limit - 5, 1, 180) : 120;
using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    deadline.Cancel();
};
var ct = deadline.Token;
try
{
    if (mode is "decision" or "decision-models")
    {
        var issue = option ?? Evidence.Read(Evidence.Kit("issue.json"))[0].Text;
        Console.WriteLine(JsonSerializer.Serialize(await DecisionDemo.Run(mode == "decision-models", issue, ct), Evidence.Json));
        return 0;
    }
    if (mode is "schedule" or "my-schedule")
    {
        // All of the configured Work IQ server's tools are discoverable; delegated rights
        // and the lab's permission policy decide which operations can actually run.
        await using var calendarClient = new CopilotClient(new CopilotClientOptions
        {
            Mode = CopilotClientMode.CodingAgent,
            Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/runtime"))
        });
        string? calendarMode = args.Skip(1).FirstOrDefault(a => a != "--typed");
        Console.WriteLine(await CalendarLab.Run(calendarClient, mode == "my-schedule", calendarMode, args.Contains("--typed"), ct));
        return 0;
    }
    await using var client = new CopilotClient(new CopilotClientOptions
    {
        Mode = CopilotClientMode.Empty,
        Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/runtime"))
    }); // lazy: pure code paths never start the runtime
    Row[] Rows() => Evidence.Read(option ?? Evidence.Kit("issue.json"));
    Task<Citation> Extract(Row[] rows, string profile, string feedback, CancellationToken token)
    {
        CreateSessionOptions? options = profile switch
        {
            "plain" => null,
            "guided" => new()
            {
                Skills = { Enabled = true, Directories = [Path.Combine(AppContext.BaseDirectory, "kit", "skills")] },
                Tools = { AvailableTools = ["skill"] }
            },
            "glossary" => GlossaryDemo.CreateOptions(),
            _ => throw new InvalidDataException($"Unknown profile: {profile}")
        };
        return IssueDemo.Run(client, rows, token, feedback, options);
    }
    object? result;
    switch (mode)
    {
        case "models":
            await client.StartAsync(ct);
            result = (await client.ListModelsAsync(ct)).Select(m => new { m.Id, m.Billing, m.Capabilities }).ToArray();
            break;
        case "brief":
            var rows = Rows();
            var pick = await IssueDemo.Run(client, rows, ct);
            result = Evidence.Grounded(pick, rows) ? pick : throw new InvalidDataException("Quote not in source.");
            break;
        case "my-brief":
            result = await Student.Brief(client, Rows(), ct);
            break;
        case "glossary":
            result = await GlossaryDemo.Run(client, ct);
            break;
        case "haiku":
            result = await DelegationDemo.Run(client, ct);
            break;
        case "relay":
            result = await Harness.Relay(Rows(), Extract, ct);
            break;
        case "my-relay":
            result = await Student.Relay(Rows(), Extract, ct);
            break;
        case "score":
        case "my-score":
        case "rehearse":
        case "my-rehearse":
            // Rehearsal has an intentionally bad first response and a source-backed second one. No model or AXII.
            Clerk simulated = (r, p, feedback, token) => Task.FromResult(feedback == ""
                ? new Citation(-1, "invented") : new Citation(r[1].StartSec, r[1].Text));
            result = await MiniScore.Run(MiniScore.Load(option ?? Evidence.Kit("score.yaml")), Evidence.Read(Evidence.Kit("issue.json")),
                mode.EndsWith("rehearse") ? simulated : Extract, ct, mode.StartsWith("my-") ? Student.Order : MiniScore.Order,
                mode.StartsWith("my-") ? Student.Verify : Harness.Verify);
            break;
        case "remember":
            Memory.Remember(option ?? "");
            result = Memory.Clock();
            break;
        case "remember-owner":
            Memory.RememberOwner(option ?? "");
            result = option;
            break;
        case "mine":
            var mine = Memory.MyRows(Rows()); // filter in code before sending any text to the model
            var myPick = mine.Length == 0 ? new Citation(null, null) : await Extract(mine, "guided", "", ct);
            result = Evidence.Grounded(myPick, mine) ? Memory.Render(myPick) : throw new InvalidDataException("Quote outside personal scope.");
            break;
        case "forget":
            Memory.Forget();
            result = Memory.Clock();
            break;
        case "axii":
        case "my-axii":
            var strategy = mode == "my-axii" ? (option == "score" ? "my-score" : "student") : option ?? "hybrid";
            result = await Detective.Answer(client, strategy, Extract, ct);
            break;
        case "check":
        case "my-check":
            result = await Checkpoints.Run(mode == "my-check", (option ?? "all").ToUpperInvariant(), ct);
            break;
        default:
            Console.Error.WriteLine("schedule [--plan|--practice] | models | decision-models | decision [issue text] | brief [source] | glossary | haiku | relay | score [yaml] | rehearse [yaml] | remember seconds|clock | remember-owner NAME | mine | forget | axii [baseline|score] | check. Learner commands: see LABS.md.");
            return mode == "help" ? 0 : 1;
    }
    Console.WriteLine(JsonSerializer.Serialize(result, Evidence.Json));
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"{ex.GetType().Name}: {ex.Message}");
    return 1;
}
