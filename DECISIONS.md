# Demo: route an issue with Microsoft-Decision-1.1

**Teaching question:** the next line of the application needs a queue name. Why start a chat session and parse a sentence when the choices are already known?

For standalone workshop files, see [Demo/10_decision](Demo/10_decision/README.md): catalog discovery, choice-based routing, and a combined boolean/score call.

Open [DecisionDemo.cs](agent/DecisionDemo.cs). This uses the same official `Microsoft.Copilot.SDK` 2.0.4 NuGet package as [the first chat example](examples/FirstTurn.cs). It calls a different **experimental RPC**:

| | Chat / structured response | Decision |
|---|---|---|
| Entry point | `client.CreateSessionAsync(...)`, then `session.SendAndWaitAsync(...)` | `client.Rpc.Decisions.AskAsync(...)` — no session |
| Input | Prompt and conversation state | One context plus named choice, boolean or score questions |
| Here | Extract an arbitrary verbatim issue comment into `Citation` | Select `docs`, `product` or `needs_info`; the application handles ties/refusals as `manual_review` |
| Where to find models | `client.ListModelsAsync()` | `(await client.Rpc.Models.ListAsync(ct)).DecisionModels` |

## Decision-model walkthrough (week one, slide 32)

From the workshop directory after `dotnet build agent`:

```powershell
$dll = 'agent/bin/Debug/net10.0/Agent.dll'
dotnet $dll decision-models                  # IDs offered by THIS runtime/account
dotnet $dll decision                         # first comment in kit/issue.json
dotnet $dll decision 'Export produces an empty file even when there are saved rows.'
```

1. Show the three options and descriptions in `DecisionDemo.cs` before sending anything. Ask which queue should receive the issue.
2. Show the **requested catalog ID**, the **reported upstream ID** if available, and the typed choice. No GitHub issue is created or modified. A correct type can still be the wrong queue; use labeled issues to evaluate it.
3. If time permits, change the input to an ambiguous report. Read the actual selection and discuss when a human should triage it. Runtime latency excludes client startup and catalog discovery; token counts alone are not a price.

## Recorded fallback from this workshop

On 1 December 2026 with runtime **1.0.117**, the demo issued this input: `Rin: The install guide lists the old package name. Who can update it?`

| Requested ID | Returned `Model` | Returned `UpstreamModel` | Queue | Runtime latency | Input / output tokens |
|---|---|---|---|---:|---:|
| `microsoft-decision-1` | `microsoft-decision-1` | `microsoft-decision-1.1` | `docs` | 319 ms | 72 / 1 |
| `microsoft-decision-1-1` | `microsoft-decision-1-1` | `microsoft-decision-1.1` | `docs` | 334 ms | 72 / 1 |

These are two actual calls, not timing averages. The second catalog spelling has **hyphens**; the upstream spelling has a **dot**. Do not construct catalog IDs from a display or upstream name. The program defaults to `microsoft-decision-1` and checks for an exact match; to try another ID explicitly, set `WORKSHOP_DECISION_MODEL` to one from `decision-models`. A catalog alias may change its backend on another date. The ordinary `WORKSHOP_MODEL` setting controls chat only.

The demo opts into `DECISIONS_API` in the spawned runtime's `COPILOT_CLI_ENABLED_FEATURE_FLAGS`, preserving existing flags and inherited environment. This does not grant account access. If the route is unavailable, show the recorded table as such and continue the labs; no hidden chat substitution, Foundry deployment or separate key is required. See the [SDK release introducing decisions](https://github.com/github/copilot-sdk/releases/tag/v1.0.31), [versioned SDK RPC source](https://github.com/microsoft/copilot-sdk/blob/v2.0.4/dotnet/src/Generated/Rpc.cs), [Microsoft's 1.1 release](https://commandline.microsoft.com/microsoft-decision-model-ga/), and [Orchestra's independent alias check](https://github.com/MoaidHathot/Orchestra/blob/main/docs/decisions.md#which-model-is-called).
