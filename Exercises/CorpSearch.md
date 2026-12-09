# Standalone corporate research: search → fleet → advice

Each exercise is **one `.cs` file**. Its packages, MCP allowlists, browser authentication and session code are in that file. Run from the repository root with .NET 10+ and `copilot login`. Supply a question after `--`, or run with no arguments to type one.

| File | What changes |
|---|---|
| [09 · Corporate search](09_CorpSearch.cs) | One agent chooses sources and answers with links or record IDs. `[TOOL]` shows its actual calls. |
| [10 · Fleet search](10_CorpSearch_Fleet.cs) | `Fleet.StartAsync(..., wait: true)` dispatches one named agent per configured source. Each worker can use only its own tools. Compare `START`/`DONE` times and source coverage: starting a worker alone doesn't prove a search succeeded. |
| [11 · Frontier recommendation](11_CorpSearch_Frontier.cs) | C# collects individual tool results, citations, worker reports and gaps from Fleet. A separate frontier agent receives that packet and produces an explanation, recommended next step, and a draft follow-up. It has no tools to send or modify anything. |

### Rehearse without a tenant

```powershell
$env:PERSONAL_SEARCH_PRACTICE = '1'
dotnet run --file Exercises/09_CorpSearch.cs -- 'What is blocking the Sundial launch?'
dotnet run --file Exercises/10_CorpSearch_Fleet.cs -- 'Is the launch ready? Cite every source.'
dotnet run --file Exercises/11_CorpSearch_Frontier.cs -- 'What should Mina do before Friday? Draft her next message.'
```

Practice uses **three fictional, in-process read tools** (Teams, mail and EngHub); the SDK, Fleet scheduling and model calls are real. Compare the recommendation with the evidence: `teams:T7` names the checklist owner, `mail:M2` identifies a missing report, and `eng:E3` gives the release procedure.

If the coordinator launches background tasks, the end of its turn can precede `DONE`. Exercises 10 and 11 keep the session open until each started worker completes or fails. Exercise 11 hands off the returned text, native content blocks, structured data and citations; it doesn't rely on the coordinator having written a final summary.

### Connect live MCPs

1. Remove `PERSONAL_SEARCH_PRACTICE` from your environment. Use the same `CORP_TENANT_ID`, `VSCODE_CLIENT_ID` and `VSCODE_AUDIENCE` as your Orchestra registrations (see [the connection table](PersonalSearch.md#connect-live-sources)). Work IQ uses its own public client, loopback redirect and `WorkIQAgent.Ask` scope. The other five Agent 365 connections are **Calendar, Mail, Teams, Me, and M365 Copilot**, with the original named read tools. Auth tokens are requested for a specific server name **and** URL; a shared Entra credential serves the five Agent 365 servers.
2. Open the **[EngHub setup guide](https://eng.ms/docs/help/copilotinfo/mcp)** in your signed-in engineering browser. These three live exercises require EngHub, so forgetting it produces a setup message rather than silently dropping a source. The guide URL is not the MCP server URL. Choose the transport provided by the guide:
   - **HTTPS/Entra:** set `ENGHUB_MCP_URL` to the actual endpoint, `ENGHUB_CLIENT_ID` to the approved public app, and `ENGHUB_MCP_SCOPES` to the space-separated delegated scopes. The demo uses the corporate tenant and `http://localhost/` redirect.
   - **Stdio:** install the documented client, set `ENGHUB_MCP_COMMAND` and `ENGHUB_MCP_ARGS` (JSON string array); the client handles its own sign-in.
   - For either transport set `ENGHUB_MCP_TOOLS` to the comma-separated **read/search tool names** advertised by that server. Do not put credentials in the URL or arguments.
3. Print the resolved allowlist **before opening any connection**: `dotnet run --file Exercises/09_CorpSearch.cs -- --sources`. Then run a question and complete browser sign-in when required. An access error is a gap, not an empty search result.

Microsoft Learn is public. To include it as an additional source, set `WORKSHOP_LEARN_TOPIC` to a public documentation query. Its search tool is constrained to that topic; the corporate question is not forwarded as the public query.

`WORKSHOP_MODEL` selects the search model. Exercise 11 checks the account's chat catalog before searching and uses `gpt-6.2-astra`, then `claude-opus-5.5` if available. Set `WORKSHOP_FRONTIER_MODEL` to require another specific approved ID. The advisor receives the retrieved business evidence, so choose a model enabled for that data. Without readable evidence it skips the recommendation; if the packet is too large it asks for a narrower question rather than silently discarding findings.
