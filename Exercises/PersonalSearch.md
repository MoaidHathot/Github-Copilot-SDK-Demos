# Build a personal search agent, one capability at a time

Run from the repository root with .NET 10+ and `copilot login`. `WORKSHOP_MODEL` optionally selects an available tool-capable model. Each invocation starts a **new** conversation.

| Step | Change to make | How to tell it worked |
|---|---|---|
| [05 · One search](05_personalSearch.cs) | Connect Work IQ and send one question. | The answer identifies a source or says what could not be verified. |
| [06 · Research](06_PersonalSearch_Research.cs) | Add the other search MCPs. Keep the session open for follow-ups. | Follow `[TOOL]` and check each citation against the returned record. |
| [07 · Recall](07_PersonalSearch_Recall.cs) | Add Zakira's **read-only** `search_memories` to the research session. | After seeding a note, ask about “my project” without giving its name. |
| [08 · Learn after the session](08_PersonalSearch_Librarian.cs) | End the chat, select the user messages, and pass them to a separate librarian. | `[SAVED]` shows its category and tags; run 07 in another process to use it. |

### Try the whole flow with practice data

The model is real; practice mode replaces **all** corporate/public search services with a local keyword tool over three fictional records. It needs no tenant sign-in. Zakira is needed only for 07–08.

```powershell
$env:PERSONAL_SEARCH_PRACTICE = '1'
dotnet run --file Exercises/05_personalSearch.cs -- 'When is the Sundial launch review?'
dotnet run --file Exercises/06_PersonalSearch_Research.cs -- 'Who owns the Sundial checklist? Cite the record.'
dotnet tool install --global Zakira.Exchange --version 0.3.1
dotnet run --file Exercises/08_PersonalSearch_Librarian.cs
# Enter these as three separate lines:
# My project is Sundial, the launch timer.
# When preparing my checklist, put the owner first and the deadline second.
# /done
dotnet run --file Exercises/07_PersonalSearch_Recall.cs -- 'Who owns the checklist for my project? Use my usual checklist format.'
```

With no arguments, 06–08 read lines until `/done` or EOF. With arguments they run one turn. For a seeded DB before teaching 08, run `dotnet run --file Demo/09_memory/01_ZakiraRecall.cs -- seed`.

### Connect live sources

Remove the practice switch: `Remove-Item Env:PERSONAL_SEARCH_PRACTICE -ErrorAction SilentlyContinue`. [SearchSources.cs](PersonalSearch/SearchSources.cs) ports the remote search entries from Orchestra into SDK settings; attendees need no copy of Orchestra. Authentication is delegated browser sign-in, separate from `copilot login`. Use the public client registrations, redirect URIs, tenant consent and licences approved for your tenant. No client secret or pasted token is needed.

| Setting | Used by |
|---|---|
| `CORP_TENANT_ID` | Entra tenant GUID; also forms the tenant-specific Agent 365 MCP URLs. Needed from 05 onward. |
| `WORKIQ_CLIENT_ID` (optional) | Defaults to the Work IQ public client used in Orchestra. Its delegated scope is `fdcc1f02-fc51-4226-8753-f668596af7f7/WorkIQAgent.Ask` and its loopback redirect is `http://localhost:12798/`. |
| `VSCODE_CLIENT_ID`, `VSCODE_AUDIENCE` | From 06 onward: approved public client and resource for Agent 365, using `<audience>/.default` and `http://localhost/`. |

The Work IQ allowlist is `ask`/`retrieve`. The other entries are mail search/get, calendar list/timezone, Teams search/list/presence, `copilot_chat`, and `GetMyDetails`. The auth callback matches **both server name and URL** before supplying a token. The multi-source agent can also look up public documentation with Microsoft Learn.

Check your configuration before signing in: `dotnet run --file Exercises/06_PersonalSearch_Research.cs -- --sources` prints the tool allowlist without opening any connections or querying corporate data.

**EngHub:** Open the [Eng.ms MCP setup guide](https://eng.ms/docs/help/copilotinfo/mcp) with your engineering account. The guide requires sign-in; its page URL is **not** an MCP endpoint. Use the actual server settings and exact read/search tool names shown for your environment:

- **Remote Entra MCP:** set `ENGHUB_MCP_URL`, `ENGHUB_CLIENT_ID`, `ENGHUB_MCP_SCOPES` (space-separated), and `ENGHUB_MCP_TOOLS` (comma-separated). This connection uses its own token scope and the corporate tenant.
- **Local stdio MCP:** set `ENGHUB_MCP_COMMAND`, `ENGHUB_MCP_ARGS` (a JSON string array), and `ENGHUB_MCP_TOOLS` instead. Install the guide's client first. Use one transport only. If neither is configured, research explicitly reports that EngHub was skipped.

### What survives the session?

The librarian uses a tool-free structured-output model (`WORKSHOP_MEMORY_MODEL`, or `WORKSHOP_MODEL` by default). It sees only user turns; tool results, assistant answers and corporate documents returned by search are not part of its input. C# checks that each note quotes an actual user turn, has one of three categories (`project`, `procedure`, `preference`) and has tags. An append-only Zakira MCP stores the note. Identical quotes in the same category use the same key. Retrieval uses personal memory as context, not as fresh evidence about a meeting or document.

By default the SQLite database is `.workshop/personal-search/memories.db`, beside the SDK's `runtime` directory. Use a separate private `PERSONAL_SEARCH_HOME` per attendee (and for practice versus live data). Normal SDK session history is distinct from curated memory. To inspect notes: `zakira list --db .workshop/personal-search/memories.db`. To reset, stop the demos and remove **your own workshop data directory**. See the [standalone memory demos](../Demo/09_memory/README.md) to teach this part without corporate search.
