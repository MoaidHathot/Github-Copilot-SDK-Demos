#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

// Start in one process, then run the printed commands in fresh processes.
var action = args.FirstOrDefault() ?? "start";
string id;
if (action == "start")
{
    id = "workshop-" + Guid.NewGuid().ToString("N");
}
else if (args.Length == 2 && args[1].StartsWith("workshop-") && Guid.TryParseExact(args[1][9..], "N", out _))
{
    id = args[1];
}
else
{
    Console.Error.WriteLine("Use start, resume <printed workshop ID>, or forget <printed workshop ID>.");
    return 1;
}
await using var client = new CopilotClient(new CopilotClientOptions
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/sessions"))
});
await client.StartAsync();
if (action == "start")
{
    string code = Guid.NewGuid().ToString("N")[..8];
    await using var session = await client.CreateSessionAsync(new CreateSessionOptions
    {
        SessionId = id,
        Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL"),
        Tools = { AvailableTools = [] }
    });
    await session.SendAndWaitAsync($"The release code for this conversation is {code}. Reply OK.");
    Console.WriteLine($"Release code: {code}\nSession: {id}\nNext: dotnet run --file examples/Sessions.cs -- resume {id}");
}
else if (action == "resume")
{
    #region resume
    await using var session = await client.ResumeSessionAsync(id, new ResumeSessionOptions
    {
        Tools = { AvailableTools = [] }
    });
    var reply = await session.SendAndWaitAsync("What release code was I given? Return only the code.");
    #endregion
    Console.WriteLine(reply?.Data.Content);
    Console.WriteLine($"Cleanup: dotnet run --file examples/Sessions.cs -- forget {id}");
}
else if (action == "forget")
{
    await client.DeleteSessionAsync(id);
    Console.WriteLine($"Deleted session {id}.");
}
else
{
    Console.Error.WriteLine("Unknown command.");
    return 1;
}
return 0;
