#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new CopilotClientOptions
{
    Mode = CopilotClientMode.CodingAgent
});
await using var session = await client.CreateSessionAsync(new());
var reply = await session.SendAndWaitAsync(
    "Write a GitHub issue title for this bug report. Reply with the title only.\n" +
    "The app crashes when I export an empty CSV.");
Console.WriteLine(reply?.Data.Content);
