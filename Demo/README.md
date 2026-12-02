# Standalone SDK demos

Run these files **from the repository root** with .NET 10 or later and a signed-in GitHub Copilot account. Each `.cs` file references `Microsoft.Copilot.SDK` 2.0.4 directly; no project or launcher is needed.

```powershell
dotnet run --file Demo/04_prompts/00_Sequential.cs
dotnet run --file Demo/05_skills/01_SkillOptions.cs
dotnet run --file Demo/06_agents/03_AgentOrchestration.cs
```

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
| [00 Single agent](06_agents/00_SingleAgent.cs) | Register a `CustomAgentConfig` and select it through `session.Rpc.Agent`. |
| [01 Agent skills](06_agents/01_AgentSkills.cs) | Assign `release-note` to the writer with `CustomAgentConfig.Skills`. |
| [02 Subagents](06_agents/02_Subagents.cs) | The parent delegates with `task`. `[START]` and `[DONE]` are runtime events from the reviewer. |
| [03 Agent orchestration](06_agents/03_AgentOrchestration.cs) | C# runs a copywriter and tester concurrently, then passes **both** outputs to an editor for a single response. |
| [04 Fleet mode](06_agents/04_FleetMode.cs) | `session.Rpc.Fleet.StartAsync(..., wait: true)` lets the runtime coordinate the workers. Watch `[WORKER]` and the coordinator's checklist. |
