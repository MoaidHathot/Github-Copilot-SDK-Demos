#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project ../../Exercises/PersonalSearch/Workshop.csproj

using Microsoft.Copilot;
using PersonalSearch;

await using var client = Workshop.Client();
if (args is ["seed"])
{
    await MemoryStore.SaveAsync(client, [new("project", "My project is Sundial, the launch timer.", ["sundial", "timer"])]);
    return;
}

var options = new CreateSessionOptions { Model = Workshop.Model, Permissions = { OnRequest = PermissionHandler.ApproveAll } };
MemoryStore.AddRecall(options);
await using var reader = await client.CreateSessionAsync(options);
await Workshop.ChatAsync(reader, args.Length == 0 ? ["What project did I say I was working on?"] : args);
