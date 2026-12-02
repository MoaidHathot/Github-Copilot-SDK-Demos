#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

// Prepare a file with random content.
var directory = Directory.CreateTempSubdirectory("copilot-demo-");
var code = Guid.NewGuid().ToString("N");

File.WriteAllText(Path.Combine(directory.FullName, "secret.txt"), code);

// Create the Copilot client.
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.CodingAgent
});

// Create a session.
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    WorkingDirectory = directory.FullName,
    Permissions = new()
    {
#pragma warning disable MCPSDK001
        OnRequest = (request, invocation) =>
        {
            PermissionDecision decision = request switch
            {
                PermissionRequestRead => PermissionDecision.ApproveOnce(),
                PermissionRequestShell => PermissionDecision.Reject("Shell execution is forbidden."),

                _ => PermissionDecision.ApproveOnce()
            };

            return Task.FromResult(decision);
        }
    }
});

// Send a prompt.
var response = await session.SendAndWaitAsync("Read secret.txt and tell me its exact content. Do not guess.");

Console.WriteLine($"Copilot: {response?.Data.Content}");
Console.WriteLine($"Expected: {code}");



