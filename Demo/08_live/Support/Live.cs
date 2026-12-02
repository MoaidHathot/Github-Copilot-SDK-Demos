using System.Globalization;
using Microsoft.Copilot;

public static class Live
{
    public static string Model => Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto";

    public static CopilotClient Client() => new(new CopilotClientOptions
    {
        Mode = CopilotClientMode.Empty,
        Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/08-live"))
    });

    public static string? DayWindow(string[] args)
    {
        var date = DateOnly.FromDateTime(DateTime.Today);
        if (args.Length > 1 || (args.Length == 1 && !DateOnly.TryParseExact(args[0], "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out date)) || date == DateOnly.MaxValue)
        {
            Console.Error.WriteLine("Pass one optional local date after --, for example: -- 2026-12-02");
            return null;
        }
        return FormattableString.Invariant($"{date:yyyy-MM-dd} in {TimeZoneInfo.Local.Id} (from {date:yyyy-MM-dd} 00:00 inclusive to {date.AddDays(1):yyyy-MM-dd} 00:00 exclusive)");
    }
}
