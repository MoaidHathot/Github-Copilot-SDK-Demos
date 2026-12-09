#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project PersonalSearch/Workshop.csproj

using PersonalSearch;

await using var client = Workshop.Client();
var options = SearchSources.Configure();
MemoryStore.AddRecall(options); // A fresh session can look up earlier aliases and procedures.
await using var session = await client.CreateSessionAsync(options);
await Workshop.ChatAsync(session, args);
