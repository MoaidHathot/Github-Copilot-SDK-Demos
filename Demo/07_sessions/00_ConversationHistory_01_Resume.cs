#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

bool pickRandom = args is ["--random"];
if (args.Length != 0 && !pickRandom)
{
    Console.Error.WriteLine("Usage: dotnet run --file Demo/07_sessions/00_ConversationHistory_01_Resume.cs [-- --random]");
    return 1;
}

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/07-sessions"))
});

await client.StartAsync();

var sessions = (await client.ListSessionsAsync()).OrderByDescending(s => s.ModifiedTime).ToArray();
if (sessions.Length == 0)
{
    Console.Error.WriteLine("No saved sessions. Run 00_ConversationHistory.cs first.");
    return 1;
}

var selected = pickRandom ? sessions[Random.Shared.Next(sessions.Length)] : sessions[0];

// Console.WriteLine("Saved sessions (most recently modified first; * = selected):");
// foreach (var item in sessions)
// {
//     string marker = item.SessionId == selected.SessionId ? "*" : " ";
//     Console.WriteLine($"{marker} {item.SessionId}  {item.ModifiedTime:u}");
// }

await using var session = await client.ResumeSessionAsync(selected.SessionId, new() { Tools = { AvailableTools = [] } });
var reply = await session.SendAndWaitAsync("What release label did I give you in this conversation? Reply with only the label, or UNKNOWN if I didn't give you one.");
Console.WriteLine($"Copilot: {reply?.Data.Content}");

return 0;
