#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

#pragma warning disable MCPSDK001 // Experimental decision catalog in SDK 2.0.4.

// The spawned runtime inherits this process's flags and login. No chat session is needed.
const string flag = "COPILOT_CLI_ENABLED_FEATURE_FLAGS";
var flags = (Environment.GetEnvironmentVariable(flag) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
Environment.SetEnvironmentVariable(flag, string.Join(',', flags.Append("DECISIONS_API").Distinct()));

await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForSpawnedStdio(baseDirectory: Path.GetFullPath(".workshop/10-decision"))
});

using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1));
await client.StartAsync(deadline.Token);

var models = (await client.Rpc.Models.ListAsync(deadline.Token)).DecisionModels;

if (models is not { Count: > 0 })
{
    Console.WriteLine("No decision models are advertised for this account.");
}
else
{
    foreach (var model in models)
    {
        Console.WriteLine(model.Id);
    }
}
