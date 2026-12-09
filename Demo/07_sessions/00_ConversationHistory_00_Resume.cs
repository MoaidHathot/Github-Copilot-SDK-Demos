#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

if (args is not [var sessionId] || string.IsNullOrWhiteSpace(sessionId))
{
    Console.Error.WriteLine("Usage: dotnet run --file Demo/07_sessions/00_ConversationHistory_00_Resume.cs -- <session-id>");
    Console.Error.WriteLine("Use the session ID printed by 00_ConversationHistory.cs.");
    return 1;
}

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/07-sessions"))
});
await using var session = await client.ResumeSessionAsync(sessionId, new() { Tools = { AvailableTools = [] } });

var reply = await session.SendAndWaitAsync("What release label did I give you in my first message? Reply with only the label.");
Console.WriteLine($"Resumed {session.SessionId}: {reply?.Data.Content}");
return 0;
