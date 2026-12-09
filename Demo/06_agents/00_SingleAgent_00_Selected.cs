#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});
var editor = new CustomAgentConfig
{
    Name = "headline-editor",
    Description = "Writes product headlines.",
    Prompt = "Respond with a single headline of no more than six words. Always finish with '!!!'",
    Tools = []
};
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    Tools = { AvailableTools = [] },
    Agents = { Definitions = [editor], Selected = editor.Name }
});

#pragma warning disable MCPSDK001 // Read back the selection made at session creation.
var current = await session.Rpc.Agent.GetCurrentAsync();
#pragma warning restore MCPSDK001
Console.WriteLine($"[AGENT] {current.Agent?.Name ?? "default"}");
var reply = await session.SendAndWaitAsync("The timer now pauses and resumes.");
Console.WriteLine(reply?.Data.Content);
