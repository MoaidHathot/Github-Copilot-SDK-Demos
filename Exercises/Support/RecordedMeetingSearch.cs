using System.Diagnostics;
using System.Text.Json;
using Microsoft.Copilot;

public static class RecordedMeetingSearch
{
    public static readonly TimeSpan ReportTimeout = TimeSpan.FromMinutes(1);

    public static bool TryGetLookupTimeout(out TimeSpan timeout)
    {
        int seconds = 240;
        if (Environment.GetEnvironmentVariable("WORKSHOP_MEETING_SEARCH_SECONDS") is { Length: > 0 } value &&
            (!int.TryParse(value, out seconds) || seconds is < 1 or > 1800))
        {
            timeout = default;
            Console.Error.WriteLine("WORKSHOP_MEETING_SEARCH_SECONDS must be an integer from 1 to 1800.");
            return false;
        }
        timeout = TimeSpan.FromSeconds(seconds);
        return true;
    }

    public static async Task<int> RunAsync(CopilotSession session, string serverName, string question,
        TimeSpan lookupTimeout, Func<string, CancellationToken, Task> writeReportAsync)
    {
        using var deadline = new CancellationTokenSource(lookupTimeout);
        string phase = "the Work IQ lookup";
        var clock = Stopwatch.StartNew();
        try
        {
            Console.Error.WriteLine($"[1/2] Looking up the recorded meeting (up to {lookupTimeout.TotalSeconds}s)...");
#pragma warning disable MCPSDK001 // MCP discovery, invocation and live tool filtering in SDK 2.0.4.
            await session.Rpc.Mcp.ListAsync(deadline.Token); // Also starts the local server on a cold session.
            var catalog = await session.Rpc.Mcp.ListToolsAsync(serverName, deadline.Token);
            var ask = catalog.Tools.FirstOrDefault(t => t.Name is "ask" or "ask_work_iq");
            if (ask is null)
            {
                Console.Error.WriteLine($"'{serverName}' did not advertise a Work IQ question tool (ask or ask_work_iq).");
                return 1;
            }
            Console.Error.WriteLine($"[TOOL] {serverName}/{ask.Name}");
            var result = await session.Rpc.Mcp.CallToolAsync(serverName, ask.Name, new { question }, deadline.Token);

            // Only the app calls Work IQ. The model formats that one result without any tools.
            phase = "JSON formatting";
            deadline.CancelAfter(ReportTimeout);
            await session.Rpc.Options.UpdateAsync(tools: new() { AvailableTools = [] }, cancellationToken: deadline.Token);
#pragma warning restore MCPSDK001
            Console.Error.WriteLine("[2/2] Formatting the available evidence as JSON...");
            await writeReportAsync(AnswerFrom(result), deadline.Token);
            return 0;
        }
        catch (Exception ex) when (ex is TimeoutException || (ex is OperationCanceledException && deadline.IsCancellationRequested))
        {
            // Timing out a wait does not stop runtime work. Abort before the caller disposes the session.
            Console.Error.WriteLine($"Timed out during {phase} after {clock.Elapsed:mm\\:ss} overall. No meeting report was produced.");
            using var grace = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                await session.AbortAsync(grace.Token);
            }
            catch (Exception)
            {
                Console.Error.WriteLine("Could not confirm the abort; closing the session.");
            }
            return 1;
        }
    }

    private static string AnswerFrom(IDictionary<string, JsonElement>? result)
    {
        if (result is not null)
        {
            if (result.TryGetValue("isError", out var error) && error.ValueKind == JsonValueKind.True)
            {
                return "Work IQ reported a tool error. No meeting was verified.";
            }
            if (result.TryGetValue("structuredContent", out var data) && data.ValueKind == JsonValueKind.Object)
            {
                return data.GetRawText();
            }
            if (result.TryGetValue("content", out var content) && content.ValueKind == JsonValueKind.Array)
            {
                var text = string.Join("\n", content.EnumerateArray()
                    .Where(b => b.ValueKind == JsonValueKind.Object && b.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                    .Select(b => b.GetProperty("text").GetString()));
                if (!string.IsNullOrWhiteSpace(text))
                {
                    return text;
                }
            }
        }
        return "Work IQ returned no readable meeting evidence.";
    }
}
