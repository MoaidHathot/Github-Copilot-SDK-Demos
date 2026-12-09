using Microsoft.Copilot;

namespace PersonalSearch;

public static class Workshop
{
    internal const string UserTurnPrefix = "workshop-user:";
    public static string Home => Directory.CreateDirectory(Path.GetFullPath(
        Environment.GetEnvironmentVariable("PERSONAL_SEARCH_HOME") ?? ".workshop/personal-search")).FullName;
    public static string Model => Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto";
    public static CopilotClient Client() => new(new()
    {
        Mode = CopilotClientMode.Empty,
        Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.Combine(Home, "runtime"))
    });

    // Arguments = one turn. No arguments = a conversation, ended by /done or EOF.
    public static async Task ChatAsync(CopilotSession session, string[] args)
    {
        using var calls = session.On<ToolExecutionStartEvent>(e => Console.Error.WriteLine($"[TOOL] {e.Data.ToolName}"));
        if (args.Length != 0)
        {
            await AnswerAsync(string.Join(' ', args));
            return;
        }
        Console.WriteLine("Enter a message, or /done to end this session.");
        while (Console.ReadLine() is { } line && line.Trim() != "/done")
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                await AnswerAsync(line);
            }
        }

        async Task AnswerAsync(string text)
        {
            // Mark console input so the librarian can distinguish it from runtime-injected messages.
            var answer = await session.SendAndWaitAsync(new MessageOptions
            {
                Prompt = text, ClientTurnId = UserTurnPrefix + Guid.NewGuid().ToString("N")
            }, timeout: TimeSpan.FromMinutes(4));
            Console.WriteLine(answer?.Data.Content);
        }
    }
}
