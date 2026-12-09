#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

// Smallest possible cross-session memory: an explicit user note in a local text file.
var home = Directory.CreateDirectory(Environment.GetEnvironmentVariable("PERSONAL_SEARCH_HOME") ?? ".workshop/personal-search").FullName;
string path = Path.Combine(home, "note.txt");
if (args is ["remember", _, ..])
{
    await File.WriteAllTextAsync(path, string.Join(' ', args.Skip(1)));
    Console.WriteLine($"Saved one note to {path}");
    return;
}
if (!File.Exists(path))
{
    Console.WriteLine("First run with -- remember \"My project is Sundial.\"");
    return;
}
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(home, "runtime"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto", Tools = { AvailableTools = [] },
    SystemMessage = new() { Mode = SystemMessageMode.Append, Content = "Use this earlier user note as context:\n" + await File.ReadAllTextAsync(path) }
});
var reply = await session.SendAndWaitAsync(args.Length == 0 ? "What project did I mention?" : string.Join(' ', args));
Console.WriteLine(reply?.Data.Content);
