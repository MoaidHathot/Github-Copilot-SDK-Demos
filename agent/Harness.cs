public delegate Task<Citation> Clerk(Row[] rows, string profile, string feedback, CancellationToken ct);
public delegate Task<Citation> Verifier(Citation draft, Row[] rows, Func<string, Task<Citation>> repair, CancellationToken ct);

public static class Harness
{
    // Two independent contexts; each child sees only its chunk. Host owns the join.
    public static async Task<Citation> Relay(Row[] rows, Clerk clerk, CancellationToken ct)
    {
        if (rows.Length == 0)
        {
            return new(null, null);
        }

        var parts = rows.Chunk((rows.Length + 1) / 2);
        var results = await Task.WhenAll(parts.Select(async part =>
        {
            var candidate = await clerk(part, "plain", "", ct);
            if (!Evidence.Grounded(candidate, part))
            {
                throw new InvalidDataException("Child returned an ungrounded quote.");
            }

            return candidate;
        }));
        return results.Where(c => c.StartSec.HasValue).MinBy(c => c.StartSec) ?? new(null, null);
    }

    // First draft already consumed one attempt. Retry only an invalid citation, never a valid abstention.
    public static async Task<Citation> Verify(Citation draft, Row[] rows, Func<string, Task<Citation>> repair, CancellationToken ct)
    {
        for (var attempt = 1; attempt <= 2; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            if (Evidence.Grounded(draft, rows))
            {
                return draft;
            }

            if (attempt == 2)
            {
                break;
            }

            Console.Error.WriteLine("Citation mismatch. One repair remains.");
            draft = await repair("The previous timestamp and full quote did not match a source row. Copy one exact pair or abstain.");
        }
        throw new InvalidDataException("Needs review: citation still invalid after two attempts.");
    }
}

public static class Memory
{
    // One workspace/user on this laptop. The user supplies both preferences explicitly.
    static string State => Environment.GetEnvironmentVariable("WORKSHOP_STATE") ?? ".workshop";
    static string ClockFile => Path.Combine(State, "clock.txt");
    static string OwnerFile => Path.Combine(State, "owner.txt");
    public static string Clock() => File.Exists(ClockFile) && File.ReadAllText(ClockFile) == "clock" ? "clock" : "seconds";
    public static void Remember(string choice)
    {
        if (choice is not ("seconds" or "clock"))
        {
            throw new ArgumentException("Choose seconds or clock.");
        }

        Directory.CreateDirectory(State);
        File.WriteAllText(ClockFile, choice);
    }
    public static void RememberOwner(string name)
    {
        if (name.Length is 0 or > 40 || !name.All(c => char.IsLetter(c) || c is ' ' or '-') || string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Supply a short workshop author name, e.g. Bo.");
        }

        Directory.CreateDirectory(State);
        File.WriteAllText(OwnerFile, name.Trim());
    }
    public static Row[] MyRows(Row[] rows)
    {
        if (!File.Exists(OwnerFile))
        {
            throw new InvalidOperationException("Set an explicit author with remember-owner first.");
        }

        var prefix = File.ReadAllText(OwnerFile) + ":";
        return rows.Where(r => r.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray();
    }
    public static void Forget()
    {
        foreach (var path in new[] { ClockFile, OwnerFile })
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
    public static Handoff Render(Citation c) => new(c, c.StartSec is int t
        ? $"[{(Clock() == "clock" ? $"{t / 60:00}:{t % 60:00}" : $"{t}s")}] {c.Quote}" : "No explicit commitment found.");
}
