#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false
#:project PersonalSearch/Workshop.csproj

using PersonalSearch;

// First step: one question, one corporate source, one sourced answer.
await using var client = Workshop.Client();
await using var session = await client.CreateSessionAsync(SearchSources.Configure(workIqOnly: true));
string question = args.Length == 0 ? "Find my next project review. Cite the meeting or message you used." : string.Join(' ', args);
var reply = await session.SendAndWaitAsync(question, timeout: TimeSpan.FromMinutes(4));
Console.WriteLine(reply?.Data.Content);
