# Standalone SDK demos

Run these files **from the repository root** with .NET 10 or later and a signed-in GitHub Copilot account. Each `.cs` file references `Microsoft.Copilot.SDK` 2.0.4 directly; no project or launcher is needed.

Keep demo setup and tool implementations in the `.cs` file being taught. Shared C# helper projects belong under `Exercises/`.

```powershell
dotnet run --file Demo/04_prompts/00_Sequential.cs
dotnet run --file Demo/05_skills/01_SkillOptions.cs
dotnet run --file Demo/06_agents/03_AgentOrchestration.cs
```

### [00 · Foundation](00_Foundation/)

[01 Streaming events](00_Foundation/01_StreamingEvents.cs) prints the assistant's text as it arrives. Enable `Events.Streaming`, subscribe to `AssistantMessageDeltaEvent` before sending, and watch the same turn end with `SessionIdleEvent`.

### [02 · Tools](02_Tools/) · local Zakira MCP servers

[06 Local Zakira.Recall](02_Tools/06_LocalMcp_ZakiraRecall.cs) launches `recall mcp` over stdio. Install the [Zakira.Recall](https://github.com/MoaidHathot/Zakira.Recall) .NET tool and make sure `recall --help` works in the terminal where you run the demo:

```powershell
dotnet tool install --global Zakira.Recall --version 0.6.1
dotnet run --file Demo/02_Tools/06_LocalMcp_ZakiraRecall.cs
dotnet run --file Demo/02_Tools/06_LocalMcp_ZakiraRecall.cs -- --providers
```

The default prompt fetches a Microsoft Learn page and cites it. Look for `[TOOL] zakira-recall-web_fetch`. Fetch uses a browser (Edge by default); see [Recall's browser setup](https://github.com/MoaidHathot/Zakira.Recall/blob/main/skills/zakira-recall/references/setup.md#2-browser-runtime) for Chromium. `--providers` calls `web_list_providers` to inspect the registered search providers without fetching a page.

[10 YouTube highlights](02_Tools/10_LocalMcp_ZakiraReplay.cs) launches Recall and the latest stable [Zakira.Replay](https://github.com/MoaidHathot/Zakira.Replay) with `dnx`. Give it a captioned video: Copilot uses Recall for the title and selects up to three moments from Replay's transcript. Replay captures a JPEG at each chosen timestamp. The last line prints the full path to `highlights.md`; its image links are relative to the report.

```powershell
dnx Zakira.Replay --yes -- deps install media   # once, if current yt-dlp and ffmpeg aren't already available
dotnet run --file Demo/02_Tools/10_LocalMcp_ZakiraReplay.cs -- "https://youtu.be/jNQXAC9IVRw"
```

If captions work but YouTube returns no frames, run `dnx Zakira.Replay --yes -- doctor` and update the `yt-dlp` it lists. An existing `ZAKIRA_REPLAY_YTDLP_PATH` takes precedence over Replay’s portable installation.

### [04 · Prompts](04_prompts/)

Each sequential demo uses one session. Each turn finishes before the next starts, so a follow-up can refer to an earlier answer or tool result. Changes made with `SetToolsAsync` or `SetModelAsync` carry forward; a `MessageOptions` override applies to just one send. **01 Parallel** uses two sessions so its calls can run independently.

| File | What to look for |
|---|---|
| [00 Sequential](04_prompts/00_Sequential.cs) | The second turn rewrites the first answer using the same session history. |
| [01 Parallel](04_prompts/01_Parallel.cs) | `Task.WhenAll` runs independent prompts in two sessions. |
| [02 Per-call tools](04_prompts/02_PerCallTools.cs) | Look up stock, replace the stock tool with the price tool, then value the inventory using the earlier count. Watch the `[TOOL]` lines. |
| [03 Per-call models](04_prompts/03_PerCallModels.cs) | One model drafts an analogy; the second revises it in the same conversation. Optionally pass your own pair of model IDs after `--`. |
| [04 Per-call instructions](04_prompts/04_PerCallInstructions.cs) | Keep one standing system instruction. Ask for a headline on the first turn and a test for the same feature on the second. |
| [05 Reasoning effort](04_prompts/05_ReasoningEffort.cs) | Keep the same model, switch to another effort it advertises, and extend its earlier calculation. |
| [06 Inference options](04_prompts/06_InferenceOptions.cs) | Override `MaxToolTurns` for the lookup; the follow-up uses the session default. To compare tool-call batching, rerun with `-- --no-batching`. Temperature, `top_p` and seed are not standard session/turn settings in this SDK version. |

### [05 · Skills](05_skills/)

| File | What to look for |
|---|---|
| [00 Skill directory](05_skills/00_SkillDirectory.cs) | Load [local SKILL.md files](05_skills/skills/) from an explicit directory and let the model invoke a skill. |
| [01 Skill options](05_skills/01_SkillOptions.cs) | Compare the effective catalog with both local skills, one disabled by name, and skills off. No model call. |
| [02 Toggle skills](05_skills/02_ToggleSkills.cs) | Disable and re-enable a skill in the same live session. No model call. |
| [03 Skill provider](05_skills/03_SkillProvider.cs) | An `ISkillProvider` supplies a skill from memory. `[PROVIDER]` shows when the runtime reads it. |

### [06 · Agents](06_agents/)

| File | What to look for |
|---|---|
| [00 Single agent](06_agents/00_SingleAgent.cs) | Register `headline-editor` without selecting it. The default assistant answers the timer update. |
| [00 Select at creation](06_agents/00_SingleAgent_00_Selected.cs) | Set `Agents.Selected = editor.Name`. `GetCurrentAsync()` prints which agent is active before the timer update. |
| [00 Select after creation](06_agents/00_SingleAgent_01_SelectedAsync.cs) | `session.Rpc.Agent.SelectAsync(editor.Name)` switches the active agent before the send. `[AGENT]` prints the selected name. |
| [00 Delegate with the task tool](06_agents/00_SingleAgent_02_ToolAutoSelect.cs) | The parent decides whether to use `task`. Look for `[START] headline-editor` on the headline request; try `-- "What is 2 + 2?"` to compare. |
| [01 Agent skills](06_agents/01_AgentSkills.cs) | Assign `release-note` to the writer with `CustomAgentConfig.Skills`. |
| [02 Subagents](06_agents/02_Subagents.cs) | The parent delegates with `task`. `[START]` and `[DONE]` are runtime events from the reviewer. |
| [03 Agent orchestration](06_agents/03_AgentOrchestration.cs) | C# runs a copywriter and tester concurrently, then passes **both** outputs to an editor for a single response. |
| [04 Fleet mode](06_agents/04_FleetMode.cs) | `session.Rpc.Fleet.StartAsync(..., wait: true)` lets the runtime coordinate the workers. Watch `[WORKER]` and the coordinator's checklist. |
| [05 Agent-scoped tool](06_agents/05_AgentScopedTool.cs) | `Agents.Default.ExcludedTools` hides `scan_code` from the parent. The security agent's `Tools` allows it. Watch `task` → security agent → `scan_code` → the C# scanner's `SEC-904` finding. |
| [06 Specialist routing](06_agents/06_SpecialistRouting.cs) | One session registers security, performance and maintainability specialists. A full review calls all three; a narrower user prompt changes which workers start. |
| [06 Specialist routing with Fleet](06_agents/06_SpecialistRouting_00_Fleet.cs) | Run the same review with `Fleet.StartAsync`. `START`/`DONE` show worker activity; `[FLEET] Started=True` confirms Fleet activation after the turn finishes. |
| [07 Implementor/reviewer discussion](06_agents/07_ImplementorReviewer.cs) | The parent relays the implementor's draft to the reviewer, then passes the draft **and the actual critique** back to the implementor for a revision and a test. Each round prints the runtime events and answer. |
| [08 Per-agent models and tools](06_agents/08_PerAgentModelsAndTools.cs) | In one session, `inventory` gets one model and `keyboard_stock`; `pricing` gets a different model and `keyboard_price`. The parent delegates both lookups and combines their results. |
| [09 Autopilot mode](06_agents/09_AutopilotMode.cs) | Switch to Autopilot and back. The SDK's `SessionModeChangedEvent` reports each change, without a model turn. |
| [10 Autopilot checkpoints](06_agents/10_AutopilotCheckpoints.cs) | A simulated checker releases one item per conversation turn. Compare the host's actual check count and the SDK's continuation events. |
| [11 Autopilot budget](06_agents/11_AutopilotBudget.cs) | Keep Autopilot on but set `MaxContinues`. Compare `-- 0` with `-- 1` for the same two-pass writing task; `[STOP]` gives the runtime's reason. |

To compare routing, run the **same registration** with two different prompts. The timestamped `START`/`DONE` lines identify who actually ran:

```powershell
dotnet run --file Demo/06_agents/06_SpecialistRouting.cs
dotnet run --file Demo/06_agents/06_SpecialistRouting.cs -- "Focus only on repeated database work."
dotnet run --file Demo/06_agents/06_SpecialistRouting_00_Fleet.cs -- "Focus only on repeated database work."
```

Run **08** with `dotnet run --file Demo/06_agents/08_PerAgentModelsAndTools.cs`. It uses two IDs from your account's model catalog; pass `-- <inventory-model-id> <pricing-model-id>` to choose them. `ModelPolicy.Required` prevents fallback to the parent model. Compare `[CONFIG]` with `[TOOL]` and `[DONE]`: each specialist has its own tool allowlist, and `Agents.Default.ExcludedTools` hides both custom tools from the coordinator.

Try **10** twice. Both runs send the same request **once**. Interactive mode can leave work pending until another user turn; Autopilot can supply that next turn. Look for `[TURN] Autopilot continuation` and compare `[RESULT]`, rather than treating a model's claim as success. The demo has a two-minute deadline; Autopilot may stop early and is not a guarantee of completion.

```powershell
dotnet run --file Demo/06_agents/10_AutopilotCheckpoints.cs
dotnet run --file Demo/06_agents/10_AutopilotCheckpoints.cs -- --autopilot
```

### [07 · Sessions](07_sessions/)

| File | What to look for |
|---|---|
| [00 Conversation history](07_sessions/00_ConversationHistory.cs) | Send two messages to the same `SessionId`. Read the user/assistant turns back in order with `GetEventsAsync()`. |
| [00 Resume conversation history](07_sessions/00_ConversationHistory_00_Resume.cs) | Pass the ID printed by **00 Conversation history** after `--`. One follow-up asks Copilot for the original release label. |
| [00 Resume from the session list](07_sessions/00_ConversationHistory_01_Resume.cs) | List saved sessions and ask the most recently modified one for its release label. Pass `-- --random` to pick a session at random. The selected ID is marked with `*`. |
| [01 Session isolation](07_sessions/01_SessionIsolation.cs) | Give a random label only to A. Ask A and B the same question: A can recall the label; B should answer `UNKNOWN`. |
| [02 Resume a session](07_sessions/02_ResumeSession.cs) | Dispose the first handle, resume its ID and recover the original code. `DeleteSessionAsync` then removes that demo session. |
| [03 Durable sessions](07_sessions/03_DurableSessions.cs) | Start, list, resume and delete a saved conversation across separate processes using the same store. Listing and deleting do not call the model. |

Try **03** from the repository root. Each command launches a new process; the runtime keeps the history under `.workshop/07-sessions/durable` and the app only needs the ID to resume it there.

```powershell
dotnet run --file Demo/07_sessions/03_DurableSessions.cs -- start
$id = Read-Host 'Paste the durable-demo-... ID printed by start'
dotnet run --file Demo/07_sessions/03_DurableSessions.cs -- list
dotnet run --file Demo/07_sessions/03_DurableSessions.cs -- resume $id
dotnet run --file Demo/07_sessions/03_DurableSessions.cs -- delete $id
```

Compare the recovered code with the one printed by `start`. Disposing a handle preserves the stored history; deleting the session removes it. On resume, supply the tool configuration the new host should use.

### [08 · Live workday](08_live/README.md)

| File | What to look for |
|---|---|
| [00 Meeting prep](08_live/00_MeetingPrep.cs) | Outlook finds the actual occurrences. For each one, the session looks up the previous meeting and checks Work IQ for preparation you owe. |
| [01 Review queue](08_live/01_ReviewQueue.cs) | An agent with an Azure CLI skill distinguishes PRs awaiting your review from your own PRs worth checking for merge. |
| [02 My Day](08_live/02_MyDay.cs) | A coordinator hands the actual agenda to a prep specialist, asks another to check Teams, Outlook and Work IQ for open requests, and combines their evidence with a live PR queue. |

[Connection settings and run commands](08_live/README.md). Meeting prep and My Day take an optional `yyyy-MM-dd` after `--`.

### [09 · Memory](09_memory/README.md)

[One file note](09_memory/00_FileNote.cs) → [Zakira recall](09_memory/01_ZakiraRecall.cs) → [post-session librarian](09_memory/02_SessionLibrarian.cs). Each demo starts a fresh session. The last two use the same database as the [personal search exercises](../Exercises/PersonalSearch.md).

[03 Memory chat](09_memory/03_MemoryChat.cs) runs without arguments or seeding. Chat until `/exit`, wait for the librarian, then run it again and ask what it remembers.

### [10 · Decision models](10_decision/README.md)

[List decision models](10_decision/00_DecisionCatalog.cs), [route a request with a choice](10_decision/01_RouteRequest.cs), then [ask boolean and score questions together](10_decision/02_AssessEvidence.cs).
