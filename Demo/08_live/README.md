# Live workday demos

Run from the repository root with .NET 10+ and a signed-in Copilot account. These demos read **your** work data and give the selected Copilot model the evidence to summarize. `WORKSHOP_MODEL` defaults to `auto`; choose a model enabled for that data. Use a schema-capable model for Meeting Prep.

| Run | Flow |
|---|---|
| `dotnet run --file Demo/08_live/00_MeetingPrep.cs` | Read a typed Outlook agenda → for each meeting, match its previous occurrence and find prep in the invite or Work IQ recap. |
| `dotnet run --file Demo/08_live/01_ReviewQueue.cs` | A specialist with the [azdo-prs skill](skills/azdo-prs/SKILL.md) calls `az rest` for my review and author queues and inspects blocking policy evaluations. Needs only the Azure DevOps setup below. |
| `dotnet run --file Demo/08_live/02_MyDay.cs -- 2026-12-02` | Discover the agenda → hand it to meeting-prep → delegate incoming asks and PR triage → print a linked brief and prioritized next actions. |

Omit the date for **today in the machine's local time zone**. The first and third demos also accept one ISO date after `--`. Calendar reads use that local midnight-to-midnight window. Requests look back seven days, ending no later than now, starting with the five most recent Teams chats. PRs are a current snapshot. The queues show up to 20 PRs each and say when there are more.

## Microsoft 365: direct remote MCPs

Use the same Entra settings as the hosted connections in your Orchestra configuration. If they're already in your environment, the demos pick them up. Otherwise, in PowerShell:

```powershell
$env:CORP_TENANT_ID = '<tenant GUID>'
$env:VSCODE_CLIENT_ID = '<approved public desktop client ID>'
$env:VSCODE_AUDIENCE = '<Agent 365 resource audience, without /.default>'
```

Your tenant must enable the hosted tools and allow the public client's delegated access and loopback sign-in. Calendar, Mail, and Teams connect to `https://agent365.svc.cloud.microsoft/agents/tenants/{tenant}/servers/` with IDs `mcp_CalendarTools`, `mcp_MailTools`, and `mcp_TeamsServer`. Work IQ connects to `https://workiq.svc.cloud.microsoft/mcp` using the public client from [the remote Work IQ demo](../02_Tools/04_RemoteMCP_WorkIQ.cs). No proxy process is involved.

On first use, complete the SDK's browser sign-in for each requested service. `[MCP]` shows the connected read tools or the specific gap. Meeting Prep needs Calendar and uses Work IQ for recaps. My Day also reads Outlook Mail and Teams. A failed connection means **unavailable**, not “nothing to do.” The per-server tool lists and OAuth handling are in [Support/M365.cs](Support/M365.cs); the agent assignments and event listeners are in the demos themselves.

## Azure DevOps: Azure CLI

Install PowerShell 7 (`pwsh`) and Azure CLI (`az`) on `PATH`. Use an identity with read access to the project. The tool uses built-in `az rest`; it does not need the `azure-devops` extension or a PAT.

```powershell
az login --allow-no-subscriptions       # add --tenant <tenant-id> if needed
$env:AZDO_ORG = 'your-organization'     # name from https://dev.azure.com/your-organization
$env:AZDO_PROJECT = 'your project'
```

To inspect exactly what the agent will see, run `pwsh -File Demo/08_live/skills/azdo-prs/read-pr-queue.ps1 review` (or `mine`). It resolves the signed-in **Azure DevOps** identity and filters by its ID across the project. In My Day, watch `[START]`, `[TOOL]` and `[DONE]` to see which specialists actually ran before reading the final brief.
