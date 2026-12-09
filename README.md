# Agent Development with Copilot SDK · runnable demos

Run the examples from this checkout with the **.NET 10 SDK or later**. The C# files in `comparison/` and `examples/` declare their own NuGet packages. Sign in with `copilot login`; the comparison also needs the native Copilot CLI, its GitHub MCP read tools, access to `gpt-6.2-astra`, and access to public GitHub. See [SETUP.md](SETUP.md) for the labs.

For standalone examples of **MCP tools, prompts, skills, agents, and sessions**, see the [Demo index](Demo/README.md). Start with [streaming a response](Demo/00_Foundation/01_StreamingEvents.cs), or try [My Day](Demo/08_live/README.md) to pull together meeting prep, Teams and Outlook requests, and Azure DevOps PRs.

For hands-on practice with **typed JSON responses**, try the [Work IQ exercises](Exercises/README.md) over local stdio or remote HTTP: list tomorrow's meetings, then summarize your last recorded meeting from its transcript or recap.

For **personal search and memory**, follow [exercises 05–08](Exercises/PersonalSearch.md) from a one-question search to a research agent that recalls project aliases and procedures across runs. The [memory demos](Demo/09_memory/README.md) work without access to corporate data.

[Exercises 09–11](Exercises/CorpSearch.md) answer your own corporate search query with Astra 6.2 at high reasoning effort: search each MCP, run the searches in parallel with Fleet, or hand the evidence to a separate Astra session. For fixed choices and scores instead of chat, try the [decision-model demos](Demo/10_decision/README.md).

| Show | Run from the repository root | What to look for |
|---|---|---|
| [Two live Dumpify reports](comparison/Compare.cs) | `dotnet run --file comparison/Compare.cs` | CLI chooses its own GitHub tool calls; C# fetches issues and comments directly. Both emit JSON. |
| [First SDK turn](examples/FirstTurn.cs) | `dotnet run --file examples/FirstTurn.cs` | A bug report about an empty CSV becomes a short issue title. |
| [Calendar JSON, working solution](agent/CalendarLab.cs) | `dotnet run --project agent -- schedule --practice` | A JSON object with date, timeZone, meetings and partial. Start the practice MCP below. Remove `--practice` for your own Work IQ calendar. |
| Calendar as a typed result | `dotnet run --project agent -- schedule --practice --typed` | The same task using `SendAndWaitAsync<DaySchedule>`. |
| [Which issue comment accepts the work?](examples/IssueOwner.cs) | `dotnet run --file examples/IssueOwner.cs` | Ada's exact comment at 19s. `-- --unassigned` returns two nulls; `-- --wrong-time` deliberately injects bad evidence and exits 1. |
| [MCP lookup](agent/GlossaryDemo.cs) | `dotnet run --project agent -- glossary` | `glossary-lookup` runs in a separate Node process. Its answer cites `workshop-glossary/v1#needs-repro`. |
| [Load a skill](examples/Skills.cs) | `dotnet run --file examples/Skills.cs` | Read [the issue-triage skill](kit/skills/issue-triage/SKILL.md), watch for `tool: skill` on stderr, then check the selected quote. |
| [Custom C# tool and permissions](examples/CustomTool.cs) | `dotnet run --file examples/CustomTool.cs` | Watch the approval and actual handler count. Run again with `-- --deny`; the handler count must stay zero. |
| [Session persistence](examples/Sessions.cs) | `dotnet run --file examples/Sessions.cs -- start` | Run the printed `resume` command in a new process. Verify the random release code. Run `forget` to delete just that demo session. |
| [Sessionless decision API](agent/DecisionDemo.cs) | `dotnet run --project agent -- decision` | Inspect the chosen queue, requested model and reported upstream model. |
| [Week two](agent/) | `dotnet run --project agent -- rehearse` | Scripted invalid draft, bounded repair, validated YAML plan. Also try `haiku`, `relay`, `score`, `remember` and `forget`. |

**Lab A:** start `node checks/calendar-fixture.mjs` in a second terminal for the synthetic calendar. Real Work IQ uses the full configured server catalog and organizer-provisioned, delegated **WorkIQ.Read**; the application only authorizes calendar reads. GitHub sign-in alone is not Microsoft 365 consent. [LABS.md](LABS.md) links the student methods, exercises and acceptance criteria. No calendar data belongs in AXII.

**Verify without model calls:** `npm run check` (Node 22+ and .NET 10+; no npm dependencies). The Astra comparison and corporate search exercises use `gpt-6.2-astra`. Other live exercises can use `WORKSHOP_MODEL` where documented; the minimal first-turn file uses the runtime default or `COPILOT_MODEL`. Experimental SDK calls are pinned to `Microsoft.Copilot.SDK` 2.0.4.

See the [API teaching map](API-MAP.md) for slide numbers, SDK operations and learner checkpoints.
