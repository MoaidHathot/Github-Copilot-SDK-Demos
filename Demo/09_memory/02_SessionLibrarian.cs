#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project ../../Exercises/PersonalSearch/Workshop.csproj

using Microsoft.Copilot;
using PersonalSearch;

await using var client = Workshop.Client();
var options = new CreateSessionOptions { Model = Workshop.Model, Permissions = { OnRequest = PermissionHandler.ApproveAll } };
MemoryStore.AddRecall(options);
string[] userTurns;
await using (var chat = await client.CreateSessionAsync(options))
{
    await Workshop.ChatAsync(chat, args);
    userTurns = await Librarian.UserTurnsAsync(chat);
}
await Librarian.CurateAsync(client, userTurns);
