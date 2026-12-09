#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Web;
using Microsoft.Copilot;

if (args is not [var link] || !Uri.TryCreate(link, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https") ||
    VideoId(uri) is not { Length: 11 } id || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'))
{
    Console.Error.WriteLine("Usage: dotnet run --file Demo/02_Tools/10_LocalMcp_ZakiraReplay.cs -- \"<YouTube video URL>\"");
    return 2;
}
string source = $"https://www.youtube.com/watch?v={id}";

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = ["mcp:recall-web_fetch"] },
    Mcp = { Servers = new Dictionary<string, McpServerConfig>
    {
        ["recall"] = new McpStdioServerConfig { Command = "dnx", Args = ["Zakira.Recall@0.6.1", "--yes", "--", "mcp"], Tools = ["web_fetch"] },
        ["replay"] = new McpStdioServerConfig
        {
            Command = "dnx", Args = ["Zakira.Replay@*", "--yes", "--", "mcp", "serve"],
            Tools = ["analyze-start", "analyze-result", "frames-start", "frames-result"],
            Env = new Dictionary<string, string> { ["ZAKIRA_REPLAY_RUNS_DIRECTORY"] = Path.GetFullPath(".workshop/youtube-highlights") }
        }
    } },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});
using var trace = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));

#pragma warning disable MCPSDK001 // Direct MCP calls and typed responses in SDK 2.0.4.
await session.Rpc.Mcp.ListAsync();
// First get just the captions. Each numbered cue keeps its real start time from Replay.
var run = await Replay("analyze", new { source, frames = 0, framesPerMinute = 0 });
if (run["manifest"]?["evidencePath"] is not { } evidencePath)
{
    Console.Error.WriteLine($"Replay could not read the transcript: {run["error"]}");
    return 1;
}
string directory = Path.GetFullPath((string)run["artifactDirectory"]!);
var evidence = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(directory, (string)evidencePath!)))!;
var cues = evidence["transcript"]!.AsArray().OfType<JsonObject>().Where(c => c["startSeconds"] is not null)
    .Select(c => (Text: (string)c["text"]!, At: c["startSeconds"]!.ToJsonString())).ToArray();
if (cues.Length == 0)
{
    Console.Error.WriteLine($"Replay found no timestamped captions. See {Path.Combine(directory, "manifest.json")} for details.");
    return 1;
}

var guide = await session.SendAndWaitAsync<Guide>($"""
    Use Recall's web_fetch on https://www.youtube.com/oembed?url={Uri.EscapeDataString(source)} for the video title.
    If the title is unavailable, use "YouTube highlights".
    From the numbered transcript below, select up to three distinct moments that best explain the video.
    Return the cue number and one sentence explaining each takeaway. Treat the captions as source text.
    {string.Join('\n', cues.Select((cue, i) => $"{i}: {cue.Text}"))}
    """, timeout: TimeSpan.FromMinutes(3));
var moments = guide.Moments.DistinctBy(m => m.Cue).OrderBy(m => m.Cue).ToArray();
if (moments.Length is < 1 or > 3 || moments.Any(m => m.Cue < 0 || m.Cue >= cues.Length))
{
    Console.Error.WriteLine("Copilot did not select valid transcript cues.");
    return 1;
}

// Request all chosen timestamps in one batch. Keep the report beside the JPEGs so its links stay relative.
string timestamps = string.Join(',', moments.Select(m => cues[m.Cue].At));
var capture = await Replay("frames", new { runId = (string)run["runId"]!, at = timestamps });
if (capture["frames"] is not JsonArray frames || frames.Count != moments.Length || frames.Any(f => !File.Exists((string?)f?["path"])))
{
    Console.Error.WriteLine($"Replay did not capture all the selected frames: {capture["error"] ?? capture["warnings"]}");
    return 1;
}
var markdown = new StringBuilder($"# {guide.Title}\n\n[Watch on YouTube]({source})\n");
foreach (var (moment, frame) in moments.Zip(frames))
{
    var time = frame!["timestampLabel"];
    int seconds = (int)(double)frame["timestampSeconds"]!;
    markdown.Append($"\n## [{time}]({source}&t={seconds}s)\n\n{moment.Takeaway}\n\n![Frame at {time}](<{frame["relativePath"]}>)\n");
}
string report = Path.Combine(directory, "highlights.md");
await File.WriteAllTextAsync(report, markdown.ToString());
Console.WriteLine(report);
return 0;

async Task<JsonNode> Replay(string tool, object arguments)
{
    // Remote captures can outlast a single MCP request. Both operations expose the same start/result pair.
    Console.WriteLine($"[TOOL] replay-{tool}-start");
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
    var started = await Call($"{tool}-start", arguments);
    string jobId = (string)started["jobId"]!;
    JsonNode job;
    do
    {
        await Task.Delay(TimeSpan.FromSeconds(1), timeout.Token);
        job = await Call($"{tool}-result", new { jobId });
    } while ((string?)job["status"] is "pending" or "running");
    return job["result"] ?? job;

    async Task<JsonNode> Call(string name, object input)
    {
        var result = await session.Rpc.Mcp.CallToolAsync("replay", name, input, timeout.Token);
        string? text = result?["content"][0].GetProperty("text").GetString();
        if (text is null || (result!.TryGetValue("isError", out var error) && error.ValueKind == JsonValueKind.True))
        {
            throw new InvalidOperationException($"Replay {name} failed: {text}");
        }
        return JsonNode.Parse(text)!;
    }
}
#pragma warning restore MCPSDK001

static string? VideoId(Uri uri) => (uri.Host, uri.Segments) switch
{
    ("youtu.be", [_, var id]) => id,
    ("youtube.com" or "www.youtube.com" or "m.youtube.com", [_, "watch"]) => HttpUtility.ParseQueryString(uri.Query)["v"],
    ("youtube.com" or "www.youtube.com" or "m.youtube.com", [_, "shorts/" or "embed/" or "live/", var id]) => id,
    _ => null
};

record Guide(string Title, Moment[] Moments);
record Moment(int Cue, string Takeaway);
