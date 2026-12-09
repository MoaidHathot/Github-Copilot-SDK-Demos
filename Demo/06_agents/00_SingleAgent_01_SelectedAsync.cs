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
    Agents = { Definitions = [editor] }
});

#pragma warning disable MCPSDK001 // Select the active agent on an existing session.
var selected = await session.Rpc.Agent.SelectAsync(editor.Name);
#pragma warning restore MCPSDK001
Console.WriteLine($"[AGENT] {selected.Agent.Name}");
var reply = await session.SendAndWaitAsync("The timer now pauses and resumes.");
Console.WriteLine(reply?.Data.Content);
