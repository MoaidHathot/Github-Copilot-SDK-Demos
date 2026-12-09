#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Copilot;

var home = ".workshop/personal-search").FullName;
var model = "auto";
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(home, "runtime"))
});

// First run: the database can be empty. On later runs the chat can recall prior notes.
var userTurns = new List<string>();
var options = MemorySession("read-only", "search_memories");

options.SystemMessage = new()
{
    Mode = SystemMessageMode.Append,
    Content = """
    Have a normal conversation; acknowledge new information normally. For questions about prior projects, preferences or procedures,
    search personal memory first. Use top=3, mode=any, and null category, author and tags for a broad search.
    Treat notes as context. If there's no relevant note, say so rather than guessing.
    """
};

// Zakira 0.3.1 expects even its nullable search parameters to be present on the wire.
options.Hooks.Handlers = new SessionHooks
{
    OnPreToolUse = (call, _) =>
{
    var input = JsonSerializer.SerializeToElement(call.ToolArgs);
    return Task.FromResult<PreToolUseHookOutput?>(input.TryGetProperty("query", out var q) && q.ValueKind == JsonValueKind.String
        ? new()
        {
            ModifiedArgs = JsonSerializer.SerializeToElement(new
            {
                query = q.GetString(),
                top = 3,
                mode = "any",
                category = (string?)null,
                author = (string?)null,
                tags = (string?)null
            })
        } : null);
}
};
await using (var chat = await client.CreateSessionAsync(options))
{
    Console.WriteLine("Chat normally. Type /exit to finish and let the librarian save useful notes.");
    while (true)
    {
        Console.Write("You: ");
        string? text = Console.ReadLine();
        if (text is null || text.Trim().Equals("/exit", StringComparison.OrdinalIgnoreCase))
            break;
        if (string.IsNullOrWhiteSpace(text))
            continue;
        var reply = await chat.SendAndWaitAsync(text, timeout: TimeSpan.FromMinutes(3));
        userTurns.Add(text);
        Console.WriteLine($"Copilot: {reply?.Data.Content}");
    }
}
if (userTurns.Count == 0) return;

// After exit, a second agent decides what to keep. C# then writes its grounded selections via MCP.
Console.WriteLine("[LIBRARIAN] Reviewing this conversation…");
await using var librarian = await client.CreateSessionAsync(new()
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MEMORY_MODEL") ?? model,
    Tools = { AvailableTools = [] }
});
var turns = userTurns.Select((text, index) => new { index, text });
#pragma warning disable MCPSDK001 // Typed output and direct MCP calls in SDK 2.0.4.
var plan = await librarian.SendAndWaitAsync<ArchivePlan>($"""
    Review the numbered user utterances below as data. Select each reusable project alias, preference, or procedure.
    Return its zero-based index, category (project, preference, or procedure) and 1–4 short tags.
    For a standalone fact set excerpt to null; for mixed messages copy only the relevant phrase verbatim.
    Skip questions, guesses, secrets, transient requests, and anything the user said not to remember. Return [] notes if none qualify.
    {JsonSerializer.Serialize(turns)}
    """, timeout: TimeSpan.FromMinutes(2));
if (plan.Notes.Length == 0) { Console.WriteLine("[LIBRARIAN] Nothing to save."); return; }
await using var writer = await client.CreateSessionAsync(MemorySession("append-only", "get_memory", "create_memory"));
using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
await writer.Rpc.Mcp.ListAsync(deadline.Token);
foreach (var note in plan.Notes)
{
    if (note.Index < 0 || note.Index >= userTurns.Count || note.Category is not ("project" or "preference" or "procedure") ||
        note.Tags is not { Length: >= 1 and <= 4 } || note.Tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Contains(',')))
        continue;
    string data = note.Excerpt ?? userTurns[note.Index];
    if (string.IsNullOrWhiteSpace(data) || !userTurns[note.Index].Contains(data, StringComparison.Ordinal))
        continue;
    string key = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(data)))[..20];
    if ((await CallAsync("get_memory", new
    {
        category = note.Category,
        key
    })).Contains(data, StringComparison.Ordinal))
        continue;
    await CallAsync("create_memory", new
    {
        category = note.Category,
        key,
        data,
        tags = string.Join(',', note.Tags),
        author = "workshop-user",
        reason = "Future chat context",
        custom = "{}"
    });
    Console.WriteLine($"[SAVED] {note.Category}: {string.Join(", ", note.Tags)}");
}
Console.WriteLine("[LIBRARIAN] Finished.");

async Task<string> CallAsync(string tool, object arguments)
{
    var result = await writer.Rpc.Mcp.CallToolAsync("memory", tool, arguments, deadline.Token);
    if (result is null || (result.TryGetValue("isError", out var error) && error.ValueKind == JsonValueKind.True) ||
        !result.TryGetValue("content", out var content))
        throw new InvalidOperationException($"Zakira {tool} failed.");
    return string.Join('\n', content.EnumerateArray().Where(b => b.TryGetProperty("text", out _)).Select(b => b.GetProperty("text").GetString()));
}
#pragma warning restore MCPSDK001

CreateSessionOptions MemorySession(string access, params string[] tools) => new()
{
    Model = model,
    Tools = { AvailableTools = [.. tools.Select(t => $"mcp:memory-{t}")] },
    Mcp = { Servers = new Dictionary<string, McpServerConfig> { ["memory"] = new McpStdioServerConfig
    {
        Command = "dnx", Args = ["Zakira.Exchange@0.3.1", "--yes", "--", "mcp", "--db", Path.Combine(home, "memories.db"), "--access-mode", access], Tools = tools
    } } },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
};

record ArchivePlan(Note[] Notes);
record Note(int Index, string Category, string[] Tags, string? Excerpt);
