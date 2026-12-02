using System.Text.Json;

// Executable lab checkpoints. Deterministic fixtures exercise behavior even without a Copilot seat.
public static class Checkpoints
{
    public static async Task<string> Run(bool student, string lab, CancellationToken ct)
    {
        bool Run(string id) => lab == "ALL" || lab == id;
        void Check(bool ok, string why)
        {
            if (!ok)
            {
                throw new Exception(why);
            }
        }
        Row[] rows = [new(0, "Lee: Could we book it?"), new(7, "Jo: I'll book it."), new(17, "Amy: I'll print it.")];
        var yes = new Citation(7, rows[1].Text);
        var bad = new Citation(7, "approximately the quote");
        if (Run("A"))
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
            var spring = CalendarLab.TomorrowPath(DateTimeOffset.Parse("2026-03-07T17:00:00Z"), zone);
            var fall = CalendarLab.TomorrowPath(DateTimeOffset.Parse("2026-10-31T17:00:00Z"), zone);
            Check(Uri.UnescapeDataString(spring).Contains("03-08T05:00:00Z&endDateTime=2026-03-09T04:00:00Z"), "Tomorrow can span 23 hours.");
            Check(Uri.UnescapeDataString(fall).Contains("11-01T04:00:00Z&endDateTime=2026-11-02T05:00:00Z"), "Tomorrow can span 25 hours.");
            var urls = JsonSerializer.SerializeToElement(new { entityUrls = new[] { spring, "/me/messages" } });
            Check(!CalendarLab.IsRequestedWindow(urls, spring), "Reject additional resource paths in a batched fetch.");
            var denied = JsonSerializer.SerializeToElement(new { structuredContent = new { results = new[] { new { statusCode = 403 } } } });
            Check(CalendarLab.CalendarPage(denied) is null, "A denied calendar is not an empty schedule.");
        }
        if (Run("B"))
        {
            Check(Evidence.Grounded(yes, rows) && Evidence.Grounded(new(null, null), rows), "Lost a valid citation or abstention.");
            Check(!Evidence.Grounded(bad, rows) && !Evidence.Grounded(new(null, rows[1].Text), rows), "Accepted a fabricated or mixed citation.");
        }
        if (Run("C"))
        {
            Func<Row[], string, int, int, int> count = student ? Student.Count : Evidence.Count;
            Row[] terms = [new(0, "atlas"), new(2, "Atlas atlas atlas-like atlas_x Atlas2."), new(4, "atlas")];
            Check(count(terms, "ATLAS", 2, 4) == 2 && count(terms, "atlas", 4, 4) == 0, "Check repeated words, token boundaries and [start,end).");
        }
        if (Run("D"))
        {
            Func<Row[], Clerk, CancellationToken, Task<Citation>> relay = student ? Student.Relay : Harness.Relay;
            var sizes = new System.Collections.Concurrent.ConcurrentBag<int>();
            Clerk child = (part, _, _, _) =>
            {
                sizes.Add(part.Length);
                var r = part.FirstOrDefault(x => x.Text.Contains("I'll"));
                return Task.FromResult(new Citation(r?.StartSec, r?.Text));
            };
            Check(await relay(rows, child, ct) == yes && sizes.Count == 2 && sizes.Sum() == 3 && sizes.Max() == 2, "Two scoped children; join by timestamp.");
            Check(await relay([], child, ct) == new Citation(null, null) && sizes.Count == 2, "Empty rows must not call a specialist.");
        }
        if (Run("E"))
        {
            Func<Citation, Row[], Func<string, Task<Citation>>, CancellationToken, Task<Citation>> verify = student ? Student.Verify : Harness.Verify;
            var repairs = 0;
            Task<Citation> Repair(string _)
            {
                repairs++;
                return Task.FromResult(yes);
            }
            Check(await verify(yes, rows, Repair, ct) == yes && repairs == 0, "A grounded citation should stop immediately.");
            Check(await verify(new(null, null), rows, Repair, ct) == new Citation(null, null) && repairs == 0, "Abstention is terminal.");
            Check(await verify(bad, rows, Repair, ct) == yes && repairs == 1, "One repair must be enough.");
            var rejected = false;
            try
            {
                await verify(bad, rows, _ =>
                {
                    repairs++;
                    return Task.FromResult(bad);
                }, ct);
            }
            catch (InvalidDataException)
            {
                rejected = true;
            }
            Check(rejected && repairs == 2, "Invalid twice must stop for review.");
        }
        if (Run("F"))
        {
            Func<Step[], Step[]> order = student ? Student.Order : MiniScore.Order;
            var steps = MiniScore.Load(Evidence.Kit("score.yaml"));
            Check(order([.. steps.Reverse()]).Select(s => s.Type).SequenceEqual(new[] { "Read", "Prompt", "Verify", "Render" }), "A shuffled score should still work.");
            foreach (var wrong in new[] { steps[1] with { DependsOn = [steps[2].Name] }, steps[1] with { Type = "Shell" }, steps[1] with { Name = steps[0].Name }, steps[1] with { Profile = "ambient" } })
            {
                var rejected = false;
                try
                {
                    order([steps[0], wrong, steps[2], steps[3]]);
                }
                catch (InvalidDataException)
                {
                    rejected = true;
                }
                Check(rejected, $"Invalid score accepted: {wrong}.");
            }
        }
        if (lab is not ("ALL" or "A" or "B" or "C" or "D" or "E" or "F"))
        {
            throw new ArgumentException("Use A, B, C, D, E, F or all.");
        }

        return $"Passed {lab} offline checks. Semantic accuracy is a separate live evaluation.";
    }
}
