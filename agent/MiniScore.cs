using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

public record Step
{
    public required string Name
    {
        get; init;
    }
    public required string Type
    {
        get; init;
    }
    public string[] DependsOn { get; init; } = [];
    public string? Profile
    {
        get; init;
    }
}
public record Score
{
    public required Step[] Steps
    {
        get; init;
    }
}

public static class MiniScore
{
    public static Step[] Load(string file) => new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance).WithDuplicateKeyChecking().Build()
        .Deserialize<Score>(File.ReadAllText(file)).Steps;

    // A teaching dialect: exactly one source, clerk, verifier and renderer, not arbitrary scripts.
    public static Step[] Order(Step[] steps)
    {
        string[] types = ["Read", "Prompt", "Verify", "Render"];
        if (steps.Length != 4 || steps.Select(s => s.Name).Distinct().Count() != 4 || steps.Any(s => string.IsNullOrWhiteSpace(s.Name)))
        {
            throw new InvalidDataException("Need four uniquely named steps.");
        }

        var plan = new List<Step>();
        foreach (var type in types)
        {
            var candidates = steps.Where(s => s.Type == type).ToArray();
            if (candidates.Length != 1)
            {
                throw new InvalidDataException($"Need exactly one {type}.");
            }

            var s = candidates[0];
            string[] expected = plan.Count == 0 ? [] : [plan[^1].Name];
            if (!s.DependsOn.SequenceEqual(expected))
            {
                throw new InvalidDataException($"Invalid dependency of {s.Name}.");
            }

            if (s.Profile is not null && (type != "Prompt" || s.Profile is not ("plain" or "guided" or "glossary")))
            {
                throw new InvalidDataException($"Unknown or misplaced profile on {s.Name}.");
            }

            plan.Add(s);
        }
        return [.. plan];
    }

    public static async Task<Handoff> Run(Step[] steps, Row[] source, Clerk clerk, CancellationToken ct,
        Func<Step[], Step[]>? planner = null, Verifier? verifier = null)
    {
        var plan = (planner ?? Order)(steps); // validate the whole score before doing any paid work
        Row[] rows = [];
        Citation candidate = new(null, null);
        var profile = "plain";
        foreach (var step in plan)
        {
            ct.ThrowIfCancellationRequested();
            Console.Error.WriteLine($"{step.Name}: {step.Type}");
            switch (step.Type)
            {
                case "Read":
                    rows = source;
                    break;
                case "Prompt":
                    profile = step.Profile ?? "plain";
                    candidate = await clerk(rows, profile, "", ct);
                    break;
                case "Verify":
                    candidate = await (verifier ?? Harness.Verify)(candidate, rows, f => clerk(rows, profile, f, ct), ct);
                    break;
                case "Render":
                    return Memory.Render(candidate);
                default:
                    throw new InvalidDataException("Unknown handler.");
            }
        }
        throw new InvalidDataException("No render step.");
    }
}
