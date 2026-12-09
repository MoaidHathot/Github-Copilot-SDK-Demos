#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project PersonalSearch/Workshop.csproj

using PersonalSearch;

await using var client = Workshop.Client();
var options = SearchSources.Configure();
MemoryStore.AddRecall(options);
string[] userTurns;
await using (var research = await client.CreateSessionAsync(options))
{
    await Workshop.ChatAsync(research, args);
    userTurns = await Librarian.UserTurnsAsync(research);
}

// The research session is over. Classify just the user's words, then save grounded notes.
await Librarian.CurateAsync(client, userTurns);
