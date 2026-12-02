#:package Microsoft.Copilot.SDK@2.0.4

using Microsoft.Copilot;

// Prepare a file with random content.
var directory = Directory.CreateTempSubdirectory("copilot-demo-");
var code = Guid.NewGuid().ToString("N");

File.WriteAllText(Path.Combine(directory.FullName, "secret.txt"), code);

// Create the Copilot client.
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Path.GetTempPath(), "copilot-sdk-demos"))
});

// Create a session.
await using var session = await client.CreateSessionAsync(new()
{
    Model = "auto",
    WorkingDirectory = directory.FullName,
    Permissions = new()
    {
        OnRequest = PermissionHandler.ApproveAll
    },
    Tools = new()
    {
        AvailableTools = []
    }
});

// Send the exact same prompt.
var response = await session.SendAndWaitAsync(
    "Read secret.txt and tell me its exact content. Do not guess.");

Console.WriteLine($"Copilot: {response?.Data.Content}");
Console.WriteLine($"Expected: {code}");
