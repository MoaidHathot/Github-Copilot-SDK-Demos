using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.AI;

public static class Azdo
{
    public static string SkillsDirectory => Path.GetFullPath("Demo/08_live/skills");
    public static bool IsConfigured => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZDO_ORG")) &&
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AZDO_PROJECT"));

    public static AIFunction ReadQueue { get; } = AIFunctionFactory.Create(ReadQueueAsync, "read_pr_queue",
        "Read one current Azure DevOps PR queue via az rest: review (assigned to me) or mine (authored by me, with policy checks).");

    private static async Task<string> ReadQueueAsync([Description("Either review or mine")] string queue, CancellationToken ct)
    {
        if (queue is not ("review" or "mine"))
        {
            throw new ArgumentException("Choose review or mine.", nameof(queue));
        }
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Set AZDO_ORG and AZDO_PROJECT before reading pull requests.");
        }
        var start = new ProcessStartInfo("pwsh")
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
            ArgumentList = { "-NoProfile", "-NonInteractive", "-File", Path.Combine(SkillsDirectory, "azdo-prs", "read-pr-queue.ps1"), queue }
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start PowerShell 7.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            await process.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            throw new TimeoutException($"Azure DevOps {queue} queue timed out.");
        }
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"Azure DevOps {queue} queue unavailable: {(await stderr).Trim()}");
        }
        return await stdout;
    }
}
