#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project PersonalSearch/Workshop.csproj

using PersonalSearch;

// Add the M365 and engineering sources. Follow-up questions stay in this session.
var options = SearchSources.Configure();
if (args is ["--sources"])
{
    Console.WriteLine("Configured tools (no connections opened):");
    foreach (var tool in options.Tools.AvailableTools!) Console.WriteLine(tool);
    return;
}
await using var client = Workshop.Client();
await using var session = await client.CreateSessionAsync(options);
await Workshop.ChatAsync(session, args);
