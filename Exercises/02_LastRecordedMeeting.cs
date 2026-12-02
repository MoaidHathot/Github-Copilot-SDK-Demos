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
    Use Work IQ to find the most recent past meeting I attended that was recorded. An invitation alone
    does not establish attendance. Return its title, meeting date (yyyy-MM-dd in {TimeZoneInfo.Local.Id}),
    and the recording link from the source, not a meeting join link.
    Using that meeting's transcript or recap, summarize the discussion, decisions made, and agreed next steps.
    For sourceCheck, give one point from your summary, a short verbatim quote supporting it, and its source
    (transcript or recap, plus a timestamp or section if available).
    Keep verified fields and use null for unknown ones. If neither transcript nor recap is readable,
    leave summary, decisions, nextSteps and sourceCheck null. Use [] for decisions or nextSteps only when
    the source contains none. Explain in missing if no recorded meeting was found or any source or field
    needed for the answer was unavailable. Use [] for missing when the result is complete. Do not guess.
    """;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
#pragma warning disable MCPSDK001 // The SDK derives the response schema from the C# type.
var meeting = await session.SendAndWaitAsync<RecordedMeetingResponse>(prompt, serializerOptions: json, timeout: TimeSpan.FromMinutes(3));
#pragma warning restore MCPSDK001

Console.WriteLine(JsonSerializer.Serialize(meeting, json));

record RecordedMeetingResponse(
    string? Title, DateOnly? Date, string? RecordingLink, string? Summary,
    string[]? Decisions, string[]? NextSteps, SourceCheck? SourceCheck, string[] Missing);
record SourceCheck(string Point, string Quote, string Source);
