#:package Microsoft.Copilot.SDK@2.0.4
#:property PublishAot=false

using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Copilot;
using Microsoft.Extensions.AI;

if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZDO_ORG")) ||
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZDO_PROJECT")))
{
    Console.Error.WriteLine("Set AZDO_ORG and AZDO_PROJECT, then run az login. See Demo/08_live/README.md.");
    return 2;
}
if (args is ["review" or "mine"])
{
    Console.WriteLine(await ReadQueueAsync(args[0], CancellationToken.None));
    return 0;
}
var readQueue = AIFunctionFactory.Create(ReadQueueAsync, "read_pr_queue", "Read one current Azure DevOps PR queue via az rest: review or mine.");
var reviewer = new CustomAgentConfig
{
    Name = "pr-reviewer", Description = "Triage my Azure DevOps pull requests.",
    Prompt = "Read both queues using your preloaded Azure CLI skill. Base recommendations on the returned votes and policies.",
    Skills = ["azdo-prs"], Tools = [readQueue.Name]
};
await using var client = new CopilotClient(new()
{
    Mode = CopilotClientMode.Empty,
    Runtime = RuntimeConnection.ForInProcess(baseDirectory: Path.GetFullPath(".workshop/08-live"))
});
await using var session = await client.CreateSessionAsync(new()
{
    Model = Environment.GetEnvironmentVariable("WORKSHOP_MODEL") ?? "auto", EnableConfigDiscovery = false,
    Agents = { Definitions = [reviewer], Selected = reviewer.Name },
#pragma warning disable MCPSDK001 // Supply the specialist's skill from this file.
    Skills = { Enabled = true, Provider = new PrSkill() },
#pragma warning restore MCPSDK001
    Tools = { Definitions = [readQueue], AvailableTools = ["custom:read_pr_queue"] },
    Permissions = { OnRequest = PermissionHandler.ApproveAll }
});

using var tools = session.On<ToolExecutionStartEvent>(e => Console.WriteLine($"[TOOL] {e.Data.ToolName}"));
var reply = await session.SendAndWaitAsync("Which active PRs need my review, and which of mine should I check for merge? Give links, blockers and next steps.",
    timeout: TimeSpan.FromMinutes(5));
Console.WriteLine(reply?.Data.Content ?? "Review queue unavailable: no response from the specialist.");
return reply is null ? 1 : 0;

static async Task<string> ReadQueueAsync([Description("Either review or mine")] string queue, CancellationToken ct)
{
    if (queue is not ("review" or "mine")) throw new ArgumentException("Choose review or mine.", nameof(queue));
    // The model selects a queue, never a command. All az rest operations below are GETs.
    const string script = """
        $ErrorActionPreference = 'Stop'
        $env:PYTHONIOENCODING = 'utf-8'
        if ($env:AZDO_ORG -notmatch '^[a-zA-Z0-9][a-zA-Z0-9-]*$' -or [string]::IsNullOrWhiteSpace($env:AZDO_PROJECT)) { throw 'Set AZDO_ORG and AZDO_PROJECT.' }
        $org = "https://dev.azure.com/$env:AZDO_ORG"
        $project = "$org/$([Uri]::EscapeDataString($env:AZDO_PROJECT))"
        function Read-Azdo([string]$uri, [string[]]$query) {
            $json = & az rest --method get --uri $uri --resource 499b84ac-1321-427f-aa17-267ca6975798 --uri-parameters @query --only-show-errors --output json
            if ($LASTEXITCODE -ne 0) { throw 'az rest failed. Check az login and project access.' }
            ($json -join "`n") | ConvertFrom-Json -Depth 50
        }
        $me = (Read-Azdo "$org/_apis/connectionData" 'api-version=7.1-preview.1').authenticatedUser.id -as [guid]
        if (!$me -or $me -eq [guid]::Empty) { throw 'Azure DevOps did not return a signed-in identity.' }
        $role = if ($env:PR_QUEUE -eq 'mine') { 'creatorId' } else { 'reviewerId' }
        $page = Read-Azdo "$project/_apis/git/pullrequests" @('api-version=7.1', 'searchCriteria.status=active', "searchCriteria.$role=$me", '$top=21')
        if ($null -eq $page.value) { throw 'Missing PR list.' }
        $items = @(foreach ($pr in ($page.value | Select-Object -First 20)) {
            $id = $pr.pullRequestId; $policies = $null; $policyError = $null
            if ($role -eq 'creatorId' -and !$pr.isDraft -and $pr.mergeStatus -eq 'succeeded') {
                try {
                    $artifact = "vstfs:///CodeReview/CodeReviewId/$($pr.repository.project.id)/$id"
                    $checks = Read-Azdo "$project/_apis/policy/evaluations" @('api-version=7.1-preview.1', "artifactId=$artifact", '$top=101')
                    if ($null -eq $checks.value -or $checks.value.Count -gt 100) { throw 'Incomplete policy evaluations.' }
                    $policies = @($checks.value | Where-Object { $_.configuration.isEnabled -and $_.configuration.isBlocking } |
                        ForEach-Object { @{ name = $_.configuration.type.displayName; status = $_.status } })
                } catch { $policyError = $_.Exception.Message }
            }
            [ordered]@{
                id = $id; title = $pr.title; link = "$project/_git/$($pr.repository.id)/pullrequest/$id"
                draft = $pr.isDraft; mergeStatus = $pr.mergeStatus; autoComplete = [bool]$pr.autoCompleteSetBy
                myVote = ($pr.reviewers | Where-Object id -EQ $me | Select-Object -First 1).vote
                reviewers = @($pr.reviewers | Select-Object displayName, isRequired, vote)
                blockingPolicies = $policies; policyError = $policyError
            }
        })
        [ordered]@{ queue = $env:PR_QUEUE; asOf = [DateTimeOffset]::UtcNow; more = $page.value.Count -gt 20; items = $items } | ConvertTo-Json -Depth 8 -Compress
        """;
    var start = new ProcessStartInfo("pwsh")
    {
        UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
        ArgumentList = { "-NoProfile", "-NonInteractive", "-Command", script }
    };
    start.Environment["PR_QUEUE"] = queue;
    using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start PowerShell 7.");
    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
    timeout.CancelAfter(TimeSpan.FromMinutes(2));
    var stdout = process.StandardOutput.ReadToEndAsync();
    var stderr = process.StandardError.ReadToEndAsync();
    try { await process.WaitForExitAsync(timeout.Token); }
    catch (OperationCanceledException)
    {
        if (!process.HasExited) process.Kill(entireProcessTree: true);
        await process.WaitForExitAsync();
        ct.ThrowIfCancellationRequested();
        throw new TimeoutException($"Azure DevOps {queue} queue timed out.");
    }
    if (process.ExitCode != 0) throw new InvalidOperationException($"Azure DevOps {queue} queue unavailable: {(await stderr).Trim()}");
    return await stdout;
}

#pragma warning disable MCPSDK001
sealed class PrSkill : ISkillProvider
{
    public Task<IReadOnlyList<SkillProviderDescriptor>> ListSkillsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<SkillProviderDescriptor>>([new() { Name = "azdo-prs", Description = "Triage the signed-in user's PRs." }]);

    public Task<string?> ReadSkillAsync(string name, CancellationToken cancellationToken = default) => Task.FromResult<string?>(name == "azdo-prs" ? """
        ---
        name: azdo-prs
        description: Triage the signed-in user's PRs.
        ---
        Call read_pr_queue twice: review and mine. For review, separate drafts and PRs already voted on from those awaiting me (myVote = 0).
        Votes 10/5 approve; -5 waits for the author; -10 rejects. For mine, suggest a final merge check only for non-drafts with
        succeeded mergeStatus, no negative votes, all required approvals and a successful policy read with every blocking policy approved or not applicable.
        A clean merge calculation is not a green build. Report unread policies as unknown, auto-complete if set, and cite PR numbers and links.
        Queues are a current snapshot; more=true means only the first 20 were inspected. Never vote or merge.
        """ : null);
}
#pragma warning restore MCPSDK001
