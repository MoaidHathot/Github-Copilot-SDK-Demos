#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Web;
using Microsoft.Copilot;


if(args.Length < 1 || string.IsNullOrWhiteSpace(args[0]))
{
    Console.Error.WriteLine("Usage: dotnet run --file Demo/02_Tools/10_LocalMcp_ZakiraReplay.cs -- \"<YouTube video URL>\"");
    return 2;
}
var source = args[0];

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
        ["replay"] = new McpStdioServerConfig
        {
            Command = "dnx", Args = ["Zakira.Replay@*", "--yes", "--", "mcp", "serve"],
            Tools = ["*"],
            Env = new Dictionary<string, string> { ["ZAKIRA_REPLAY_RUNS_DIRECTORY"] = Path.GetFullPath(".workshop/youtube-highlights") }
        }
    } },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var trace = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));

var guide = await session.SendAndWaitAsync<Guide>($"""
        Use Zakira Replay to analyze the YouTube video at {source}. Identify up to three key moments that are likely to be useful for a summary or highlight reel. For each moment, provide the timestamp (in seconds) and a brief takeaway or description of why it is important. Return the results in JSON format with the following structure:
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

