#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.Text.Json;
using Microsoft.Copilot;

// First run as-is. Then try -- --wrong-time and -- --unassigned.
Row[] comments = args.Contains("--unassigned")
    ? [new(4, "Rin: Could someone fix the guide?"), new(37, "Bo: I might be able to help.")]
    : [new(4, "Rin: Could someone fix the guide?"), new(19, "Ada: I'll update the install guide before Friday."),
       new(37, "Bo: If the example still fails, I could test it on Linux.")];
Console.Error.WriteLine(JsonSerializer.Serialize(comments, JsonSerializerOptions.Web));
await using var client = new CopilotClient(new CopilotClientOptions
{
    Mode = CopilotClientMode.CodingAgent
});
await using var session = await client.CreateSessionAsync(new CreateSessionOptions
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL"),
    Tools = { AvailableTools = [] },
    EnableConfigDiscovery = false
});
var prompt = "Find the first comment where its author personally accepts future work. " +
    "Return its time and the entire exact comment; return two nulls if nobody committed.\n" +
    JsonSerializer.Serialize(comments, JsonSerializerOptions.Web);
#pragma warning disable MCPSDK001 // Typed responses in SDK 2.0.4.
var answer = await session.SendAndWaitAsync<Citation>(prompt, serializerOptions: JsonSerializerOptions.Web);
#pragma warning restore MCPSDK001
if (args.Contains("--wrong-time"))
{
    Console.Error.WriteLine("Deliberately substituting a mismatched time for this demonstration.");
    answer = new Citation(37, "Ada: I'll update the install guide before Friday.");
}

#region validate-citation
bool abstained = answer.StartSec is null && answer.Quote is null;
bool matches = comments.Any(c => c.StartSec == answer.StartSec && c.Text == answer.Quote);
if (!abstained && !matches)
{
    Console.Error.WriteLine("Rejected: that comment did not occur at that time.");
    return 1;
}
#endregion
Console.WriteLine(JsonSerializer.Serialize(answer, JsonSerializerOptions.Web));
return 0;

record Row(int StartSec, string Text);
record Citation(int? StartSec, string? Quote);
