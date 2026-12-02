#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

const string command = "dotnet run --file Demo/07_sessions/03_DurableSessions.cs --";
const string prefix = "durable-demo-";
// Each invocation starts a new runtime. The ID and this on-disk store are what survive.
var store = Path.GetFullPath(".workshop/07-sessions/durable");
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: store)
});
await client.StartAsync();

if (args is [] or ["start"])
{
    string newId = prefix + Guid.NewGuid().ToString("N");
    string code = Guid.NewGuid().ToString("N")[..8];
    await using var session = await client.CreateSessionAsync(new()
    {
        SessionId = newId, Model = "auto", Tools = { AvailableTools = [] }
    });
    await session.SendAndWaitAsync($"The release code is {code}. Reply OK.");
    Console.WriteLine($"Saved {newId} in {store}\nCode: {code}\nNext: {command} resume {newId}");
    return 0;
}
if (args is ["list"])
{
    var saved = (await client.ListSessionsAsync()).Where(s => IsDemoId(s.SessionId)).ToArray();
    foreach (var item in saved)
    {
        Console.WriteLine($"{item.SessionId}  {item.ModifiedTime:u}");
    }
    Console.WriteLine($"Saved demo sessions: {saved.Length}");
    return 0;
}
if (args.Length != 2 || args[0] is not ("resume" or "delete") || !IsDemoId(args[1]))
{
    Console.Error.WriteLine($"Use: {command} start | list | resume <printed-id> | delete <printed-id>");
    return 1;
}

string id = args[1];
if (await client.GetSessionMetadataAsync(id) is null)
{
    Console.Error.WriteLine($"No saved demo session {id} in {store}.");
    return 1;
}
if (args[0] == "delete")
{
    await client.DeleteSessionAsync(id);
    Console.WriteLine($"Deleted {id}.");
    return 0;
}

await using var restored = await client.ResumeSessionAsync(id, new() { Tools = { AvailableTools = [] } });
var answer = await restored.SendAndWaitAsync("What release code did I give you? Return only the code.");
Console.WriteLine($"Recovered: {answer?.Data.Content}\nCleanup: {command} delete {id}");
return 0;

static bool IsDemoId(string id) => id.StartsWith(prefix, StringComparison.Ordinal) && Guid.TryParseExact(id[prefix.Length..], "N", out _);
