using Microsoft.Copilot;
using Microsoft.Copilot.Rpc;

public static class GlossaryDemo
{
#pragma warning disable MCPSDK001 // Session controls in the pinned SDK.
    public static async Task<string> Run(CopilotClient client, CancellationToken ct)
    {
        await using var session = await client.CreateSessionAsync(CreateOptions(), ct);
        using var trace = session.On<ToolExecutionStartEvent>(e => Console.Error.WriteLine($"tool: {e.Data.ToolName}"));
        const string prompt = "Look up needs-repro in our issue glossary. Give its definition and exact source identifier.";
        try
        {
            var reply = await session.SendAndWaitAsync(prompt, cancellationToken: ct);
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

    public static CreateSessionOptions CreateOptions()
    {
        var options = new CreateSessionOptions();
        #region glossary-server
        var servers = new Dictionary<string, McpServerConfig>();
        servers["glossary"] = new McpStdioServerConfig
        {
            Command = "node",
            Args = [Path.Combine(AppContext.BaseDirectory, "kit", "glossary.mjs")],
            Tools = ["lookup"]
        };
        options.Mcp.Servers = servers;
        #endregion
        options.Tools.AvailableTools = ["mcp:glossary-lookup"];
        options.Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL");
        options.EnableConfigDiscovery = false;
        options.Execution.MaxToolTurns = 3;
        options.Permissions.OnRequest = (req, _) =>
        {
            if (req is PermissionRequestMcp mcp)
            {
                Console.Error.WriteLine($"permission: MCP {mcp.ServerName}/{mcp.ToolName}");
            }

            bool allow = req.ManagedApprovalRequired != true && req is PermissionRequestMcp
            { ServerName: "glossary", ToolName: "lookup" or "glossary-lookup" };
            return Task.FromResult(allow ? PermissionDecision.ApproveOnce() : PermissionDecision.Reject("Outside this step's scope."));
        };
        return options;
    }
#pragma warning restore MCPSDK001
}
