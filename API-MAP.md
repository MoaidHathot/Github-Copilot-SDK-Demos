# Where the APIs are taught

All code paths below are relative to [Github-Copilot-SDK-Demos](https://github.com/MoaidHathot/Github-Copilot-SDK-Demos). The runtime overview on week-one slide 13 previews the parts; these lessons **use** them.

| Topic | Week / slide | Operation attendees see | How to check understanding |
|---|---|---|---|
| User prompt vs system prompt | 1 / 18, 25 | `FirstTurn.cs` sends a bug report and asks for **one title**. `CustomTool.cs` appends a standing instruction in `SystemMessage` and sends a separate question. | Which message changes per task? Which supplies session-wide guidance? |
| Context | 1 / 25, 30 | Trace an instruction, user turn, tool definition and tool result into the following model call. Resume a session containing a release code. | Predict what a fresh session can know. Distinguish a finite context window, compacted history and an application database. |
| MCPs | 1 / 20–21, 26 | Register the remote Work IQ server; compare it with a local stdio glossary. | Produce tomorrow's meeting JSON. For `glossary`, match the actual tool event and cited source. |
| Response types / validation | 1 / 20–24 | Compare prompt-requested meeting JSON with `SendAndWaitAsync<DaySchedule>`. Run `IssueOwner.cs`, then inject an incorrect timestamp. | A valid JSON shape is not sufficient evidence. Identify when null/null is correct. |
| Skills | 1 / 10, 27 | Open `kit/skills/issue-triage/SKILL.md`, configure `Skills.Directories` in `Skills.cs`, inspect activation. | Explain availability vs actual use vs a correct answer. |
| Custom tools | 1 / 28 | Register an in-process C# delegate with `CopilotTool.DefineTool` and `Tools.Definitions`. | Predict the argument schema and compare a function call with an MCP call. |
| Permissions | 1 / 29 | Run `CustomTool.cs` normally and with `--deny`; observe `Permissions.OnRequest` and the handler counter. | Why can the model see a tool it cannot execute? |
| Session management / persistence | 1 / 30; 2 / 10–11 | `Sessions.cs`: create → dispose → resume by ID in another process → delete. Week two contrasts session history with durable preferences, run state and a KB. | Recover the code without repeating it; change a preference without changing the evidence. |
| Model selection, cost and Decision API | 1 / 14, 16–17, 31–32 | Compare live Astra routes; inspect usage and decision catalog; call `client.Rpc.Decisions.AskAsync`. | Choose a model by required answer type, quality and measured cost. |
| Advanced APIs & autonomous workflows | 2 / 4, 7–12, 13–16 | Scope custom-agent definitions, attach pre/post session hooks, distinguish observation from policy, and run a validated YAML workflow. | Show an actual delegation or hook event. Demonstrate what the application refuses to do even if the model asks. |
