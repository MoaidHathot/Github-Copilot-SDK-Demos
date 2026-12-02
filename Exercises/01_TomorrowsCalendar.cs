#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Text.Json;
using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto",
    Tools = { AvailableTools = ["mcp:*"] },
    Mcp =
    {
        Servers = new Dictionary<string, McpServerConfig>
        {
            ["workiq-local"] = new McpStdioServerConfig
            {
                Command = "npx",
                Args = ["-y", "@microsoft/workiq@1.0.1", "mcp"],
                Tools = ["*"]
            }
        }
    },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

var prompt = $"""
    Use Work IQ to read my calendar for tomorrow, {DateTime.Today.AddDays(1):yyyy-MM-dd} in {TimeZoneInfo.Local.Id}.
    List my non-cancelled meetings in start-time order. For each, return its start and end as ISO 8601
    date-times with the local UTC offset, and the subject as it appears on my calendar.
    Use an empty meetings array only for a verified empty day. If the calendar can't be read, use null.
    If only part of the day is available, include just the confirmed meetings. Explain any gaps in missing;
    use [] for missing when the result is complete.
    """;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
#pragma warning disable MCPSDK001 // The SDK derives the response schema from the C# type.
var day = await session.SendAndWaitAsync<CalendarResponse>(prompt, serializerOptions: json, timeout: TimeSpan.FromMinutes(3));
#pragma warning restore MCPSDK001

day = day with { Meetings = day.Meetings?.OrderBy(m => m.Start).ToArray() };
Console.WriteLine(JsonSerializer.Serialize(day, json));

record CalendarResponse(Meeting[]? Meetings, string[] Missing);
record Meeting(DateTimeOffset Start, DateTimeOffset End, string Subject);
