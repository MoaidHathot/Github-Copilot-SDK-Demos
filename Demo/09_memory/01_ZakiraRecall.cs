#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Copilot;

bool seed = args is ["seed"];
var home = Directory.CreateDirectory(Environment.GetEnvironmentVariable("PERSONAL_SEARCH_HOME") ?? ".workshop/personal-search").FullName;
string[] tools = seed ? ["get_memory", "create_memory"] : ["search_memories"];
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(home, "runtime"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto",
    Tools = { AvailableTools = [.. tools.Select(t => $"mcp:memory-{t}")] },
    Mcp = { Servers = new Dictionary<string, McpServerConfig>
    {
        ["memory"] = new McpStdioServerConfig
        {
            Command = "zakira", Tools = tools,
            Args = ["mcp", "--database-path", Path.Combine(home, "memories.db"), "--access-mode", seed ? "append-only" : "read-only"]
        }
    } },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

if (seed)
{
    const string data = "My project is Sundial, the launch timer.";
    string key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(data)))[..20];
    using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
#pragma warning disable MCPSDK001 // Call the MCP from C#; seeding does not need a model turn.
    await session.Rpc.Mcp.ListAsync(timeout.Token);
    var existing = await session.Rpc.Mcp.CallToolAsync("memory", "get_memory", new
    {
        category = "project",
        key
    }, timeout.Token);
    if (ResultText(existing).Contains(data, StringComparison.Ordinal))
    {
        Console.WriteLine($"[EXISTS] project/{key}");
        return;
    }
    var saved = await session.Rpc.Mcp.CallToolAsync("memory", "create_memory", new
    {
        category = "project",
        key,
        data,
        tags = "sundial,timer",
        author = "workshop-user",
        reason = "User context for a later conversation",
        custom = "{}"
    }, timeout.Token);
#pragma warning restore MCPSDK001
    ResultText(saved);
    Console.WriteLine($"[SAVED] project/{key}  [sundial, timer]");
    return;
}

// On a new run the model can search the same database, but cannot change it.
using var calls = session.On<ToolExecutionStartEvent>(e => Console.Error.WriteLine($"[TOOL] {e.Data.ToolName}"));
string question = args.Length == 0 ? "What project did I say I was working on?" : string.Join(' ', args);
var reply = await session.SendAndWaitAsync($"""
    Use search_memories to answer this question from prior user notes: {question}
    Start with top 3, mode "any", and null for category, author and tags. If the notes don't answer it, say so.
    """, timeout: TimeSpan.FromMinutes(4));
Console.WriteLine(reply?.Data.Content);

static string ResultText(IDictionary<string, JsonElement>? result)
{
    if (result is null || (result.TryGetValue("isError", out var error) && error.ValueKind == JsonValueKind.True) ||
        !result.TryGetValue("content", out var content))
        throw new InvalidOperationException("Zakira memory operation failed.");
    return string.Join('\n', content.EnumerateArray().Where(b => b.TryGetProperty("text", out _)).Select(b => b.GetProperty("text").GetString()));
}
