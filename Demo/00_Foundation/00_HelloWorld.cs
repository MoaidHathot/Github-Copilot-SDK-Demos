#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.CodingAgent
});

await using var session = await client.CreateSessionAsync(new()
{
    Model = "gpt-6.2-astra",
});

Console.WriteLine("asking");
var response = await session.SendAndWaitAsync("Explain dependency injection in one sentence.");

Console.WriteLine(response?.Data.Content);
