#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/07-sessions"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = [] }
});

Console.WriteLine($"Session: {session.SessionId}");

string label = "Timer-" + Guid.NewGuid().ToString("N")[..8];

await session.SendAndWaitAsync($"The release label is {label}. Reply OK.");
await session.SendAndWaitAsync("Repeat the release label from my first message.");

// Select the conversation from the SDK's chronological event history.
foreach (var entry in await session.GetEventsAsync())
{
    switch (entry)
    {
        case UserMessageEvent user:
            Console.WriteLine($"You: {user.Data.Content}");
            break;
        case AssistantMessageEvent assistant when !string.IsNullOrWhiteSpace(assistant.Data.Content):
            Console.WriteLine($"Copilot: {assistant.Data.Content}");
            break;
    }
}
