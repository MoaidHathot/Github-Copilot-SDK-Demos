#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/07-sessions"))
});

string id;
string code = Guid.NewGuid().ToString("N")[..8];
await using (var first = await client.CreateSessionAsync(new() { Model = "auto", Tools = { AvailableTools = [] } }))
{
    id = first.SessionId;
    await first.SendAndWaitAsync($"Remember release code {code} for this conversation. Reply OK.");
    Console.WriteLine($"Created {id} with code {code}");
} // Disposing this handle leaves the session resumable.

await using (var resumed = await client.ResumeSessionAsync(id, new() { Tools = { AvailableTools = [] } }))
{
    var reply = await resumed.SendAndWaitAsync("What release code did I give you? Return only the code.");
    Console.WriteLine($"Resumed {resumed.SessionId}: {reply?.Data.Content}");
}

await client.DeleteSessionAsync(id); // Delete only the session this run created.
Console.WriteLine($"Deleted {id}.");
