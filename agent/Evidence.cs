using System.Text.Json;
using System.Text.RegularExpressions;

public record Row(int StartSec, string Text);
public record Transcript(Row[] Rows);
public record Handoff(Citation Evidence, string Display);

public static partial class Evidence
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public static string Kit(string file) => Path.Combine(AppContext.BaseDirectory, "kit", file);
    public static Row[] Read(string file) => Parse(File.ReadAllText(file));
    public static Row[] Parse(string json) => JsonSerializer.Deserialize<Transcript>(json, Json)?.Rows
        ?? throw new InvalidDataException("Expected a transcript object with rows.");

    // Verifies provenance, NOT whether the sentence is a commitment. Test that separately.
    public static bool Grounded(Citation c, Row[] rows) => (c.StartSec is null && c.Quote is null)
        || rows.Any(r => r.StartSec == c.StartSec && r.Text == c.Quote);

    [GeneratedRegex(@"[\p{L}\p{N}_-]+", RegexOptions.CultureInvariant)]
    private static partial Regex Words();
    public static int Count(Row[] rows, string term, int start, int end) => rows
        .Where(r => start <= r.StartSec && r.StartSec < end)
        .Sum(r => Words().Matches(r.Text).Count(w => w.Value.Equals(term, StringComparison.OrdinalIgnoreCase)));
}
