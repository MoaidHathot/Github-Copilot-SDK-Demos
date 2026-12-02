using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

public static class DelegationDemo
{
#pragma warning disable MCPSDK001 // Session controls in the pinned SDK.
    public static async Task<string> Run(CopilotClient client, CancellationToken ct)
    {
        var poet = new CustomAgentConfig
        {
            Name = "poet",
            Description = "Drafts short poems",
            Prompt = "Write three lines about a missing HDMI adapter.",
            Tools = []
        };
        #region subagent-options
        var options = new CreateSessionOptions();
        options.Tools.AvailableTools = ["task"]; // parent may delegate
        options.Agents.IncludedBuiltInAgents = [];
        var critic = new CustomAgentConfig
        {
            Name = "critic",
            Description = "Reviews poems",
            Prompt = "Give one concrete edit. No tools.",
            Tools = []
        };
        options.Agents.Definitions = [poet, critic];
        #endregion
        options.Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL");
        options.EnableConfigDiscovery = false;
        options.Execution.MaxToolTurns = 3;
        options.Permissions.OnRequest = (_, _) => Task.FromResult(PermissionDecision.Reject("No external tools for this demo."));
        await using var session = await client.CreateSessionAsync(options, ct);
        using var trace = session.On<SessionEvent>(e =>
        {
            if (e is ToolExecutionStartEvent tool)
            {
                Console.Error.WriteLine($"tool: {tool.Data.ToolName}");
            }
            else if (e.Type.StartsWith("subagent."))
            {
                Console.Error.WriteLine(e.Type);
            }
        });
        try
        {
            var reply = await session.SendAndWaitAsync(
                "Delegate a draft to poet and a review to critic. Return just the revised three-line poem.", cancellationToken: ct);
            return reply?.Data.Content ?? throw new InvalidDataException("No assistant message.");
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            using var grace = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                await session.AbortAsync(grace.Token);
            }
            catch
            {
                // The owned session is disposed next.
            }
            throw;
        }
    }
#pragma warning restore MCPSDK001
}
