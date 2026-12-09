#:package Microsoft.Copilot.SDK@2.0.4
#:project ../../Exercises/PersonalSearch/Workshop.csproj

using Microsoft.Copilot;
using PersonalSearch;

// Smallest possible cross-session memory: an explicit user note in a local text file.
string path = Path.Combine(Workshop.Home, "note.txt");
if (args is ["remember", _, ..])
{
    await File.WriteAllTextAsync(path, string.Join(' ', args.Skip(1)));
    Console.WriteLine($"Saved one note to {path}");
    return;
}
if (!File.Exists(path)) { Console.WriteLine("First run with -- remember \"My project is Sundial.\""); return; }
await using var client = Workshop.Client();
await using var session = await client.CreateSessionAsync(new()
{
    Model = Workshop.Model, Tools = { AvailableTools = [] },
    SystemMessage = new() { Mode = SystemMessageMode.Append, Content = "Use this earlier user note as context:\n" + await File.ReadAllTextAsync(path) }
});
var reply = await session.SendAndWaitAsync(args.Length == 0 ? "What project did I mention?" : string.Join(' ', args));
Console.WriteLine(reply?.Data.Content);
