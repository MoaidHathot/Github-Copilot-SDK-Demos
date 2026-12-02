# Participant labs

**Lab A** reads tomorrow's schedule using remote Work IQ and your own delegated Microsoft 365 identity. **Labs B–F** use [fictional issue comments](kit/issue.json): find the first author who accepted work, cite the comment, or return no match. `startSec` is elapsed time since the issue opened, used to order comments and match AXII's input format. No private GitHub repository or recording is needed.

Finish [setup](SETUP.md). Work from a clone of [Github-Copilot-SDK-Demos](https://github.com/MoaidHathot/Github-Copilot-SDK-Demos). The learner methods live in [agent/Student.cs](agent/Student.cs); the `my-*` commands intentionally report “Workshop lab …” until implemented. Commands **without** `my-` are instructor solutions. `my-check B` tests the shared evidence rule; you still need live semantic tests of your `Brief`. C–F test your actual methods.

```powershell
dotnet build agent
$dll = 'agent/bin/Debug/net10.0/Agent.dll'
```

## A · Read tomorrow's schedule with remote Work IQ · 20 minutes

**Preflight (3m).** `dotnet $dll schedule --plan` prints the endpoint, tomorrow’s date and your local time zone without accessing a mailbox or model. Set `WORKSHOP_TIME_ZONE` if needed. The organizer supplies the two public Entra IDs in [SETUP.md](SETUP.md#work-iq-for-lab-a).

**Write the agent (12m).** Implement `Student.Schedule`. The scaffold supplies the client, authenticated session options, `endpoint`, `date` and `zone`. Keep the supplied options and handlers.

1. Register a **`workiq`** entry in `options.Mcp.Servers` with `new McpHttpServerConfig { Url = endpoint }`. Leave the tool list at its default: the server advertises its catalog. The supplied identity and execution policy remain read-only.
2. Create and dispose a session with `await using var session = await client.CreateSessionAsync(options, ct)`.
3. Ask the agent to list your non-cancelled meetings for the supplied local date, earliest first, as **JSON only**. Specify the shape shown below. Return its final message. The app owns date/window calculation; attendees do not need to look up a service resource path.

```json
{"date":"2026-12-02","timeZone":"America/Los_Angeles","meetings":[{"start":"09:00","end":"09:30","subject":"Workshop planning"}],"partial":false}
```

This example uses a fictional subject. The actual date and time zone come from the scaffold. `meetings: []` means a **verified** empty day; an error is not an empty calendar. [Instructor implementation in the demos repo](https://github.com/MoaidHathot/Github-Copilot-SDK-Demos/blob/main/agent/CalendarLab.cs).

**Run and check (5m).** Rebuild, then `dotnet $dll my-schedule | ConvertFrom-Json` (PowerShell). Complete the Entra sign-in when required. Check the meetings array against your own calendar and the tool completion on stderr. A capped result must have `partial: true`. Use practice data for projection; never send personal subjects to AXII. The program requests deletion of this lab's local session on exit.

**Practice alternative / next slide:** start `node checks/calendar-fixture.mjs` in another terminal and run `dotnet $dll my-schedule --practice`. The instructor can run `dotnet $dll schedule --practice` and then `dotnet $dll schedule --practice --typed`. Both return JSON for *Workshop planning* and *Design review*; the second uses `SendAndWaitAsync<DaySchedule>`. This HTTP fixture needs Copilot access but no Entra token.

## B · Extract an accepted action from an issue · 30 minutes

**Build (15m).** Implement `Student.Brief` on `Row[]`. Serialize the supplied rows with `JsonSerializer.Serialize(rows, JsonSerializerOptions.Web)` (`System.Text.Json`). Specify *earliest*, *future*, *personal responsibility*, *verbatim including author*, and an explicit no-evidence outcome. Request `session.SendAndWaitAsync<Citation>(..., serializerOptions: JsonSerializerOptions.Web, cancellationToken: ct)`. In this SDK edition, bracket the typed call with `#pragma warning disable MCPSDK001` / `restore`. Accept two nulls or verify with `rows.Any(r => r.StartSec == answer.StartSec && r.Text == answer.Quote)`. Don't treat every “I'll” as a positive.

**Test (10m).** Build, then:

```powershell
dotnet $dll my-brief kit/issue.json             # 19; full Ada comment including punctuation
dotnet $dll my-brief kit/issue-unassigned.json  # {"startSec":null,"quote":null}
dotnet $dll my-check B                      # structural checks only
```

Add a public test outside `kit/` with an earlier red herring and an unambiguous owner using different wording. Swap with a partner *before* they see the expected answer. Score: correct row or abstention, correct time, exact quote. A truthful quotation of the wrong sentence fails the first criterion.

**Discuss (5m).** Could a perfectly formatted answer still assign an issue to someone who didn't accept it? **Hint:** [IssueDemo.cs](agent/IssueDemo.cs) shows the prompt, DTO and direct typed SDK call. **Stretch:** set `options.Skills.Enabled = true`, set `options.Skills.Directories` to the built `kit/skills` folder, and `options.Tools.AvailableTools = ["skill"]`. Run the same case and look for the actual `skill` tool event.

## C · Answer an AXII task from issue comments · 40 minutes

**Build (12m).** `Detective.Answer` already reads AXII's envelope, gets the assigned source once and handles other typed questions with Copilot. Your job is `Student.Count(rows, term, start, end)`. Filter rows by **`start <= row.StartSec < end`**. Count *all* case-insensitive whole-token matches, not rows containing a substring. For these AXII questions a token consists of Unicode letters/numbers, `_` or `-`. The term/window come from **each ask's** `given`. Rebuild and run `dotnet $dll my-check C`.

**Check the actual process boundary (8m).**

```powershell
$env:AXII_TASK_FILE = (Resolve-Path kit/public-count.json).Path
dotnet $dll my-axii
Remove-Item Env:AXII_TASK_FILE
# Expected (whitespace isn't important): {"task_id":"P-workshop-window","mentions":2}
```

Change the ask ID, the term, or the end second in a *copy* of that file. At second 89 one more `install` appears. Echo the received task ID, not the sample ID. Output one JSON object. Preserve stderr for logs.

**Compete (12m).** In [AXII.md](AXII.md), run the versioned public suite on L1. The default suite also has non-count questions; the supplied SDK fallback handles its scalar/list shapes. If the organizer opens the issue-triage round in L2, take a private draw only after your public checks pass. No organized portal? Run both public fixtures against the DLL; the mixed fixture includes a real model turn. Compare with your neighbor and leave the “rank” cell blank.

**Debrief (8m).** Record one public case ID, answer grade, billable tokens, calls and wall time; write *unmeasured* where appropriate. **Hint:** `Evidence.Count`. **Stretch:** compare all-model `axii baseline` with `my-axii` using the paired suite; look for a lost answer before celebrating lower cost. Save a public failing fixture to bring next week.

## D · Process two parts of an issue in parallel · 25 minutes

**Build (13m).** `Student.Relay` receives a `Clerk` delegate. Split into at most two nonempty chunks. For each, call `clerk(part, "plain", "", ct)` in its own context. Validate its result against **that part** and fail if it is ungrounded. Start independent tasks before awaiting them together. Choose the smallest non-null `StartSec`, else return a null/null citation. On empty input, make zero calls. A failed child is not evidence that no commitment existed.

**Check (7m).** `dotnet build agent`; `dotnet $dll my-check D`; `dotnet $dll my-relay kit/issue.json`. The offline check injects a deterministic stand-in instead of buying two model calls. Compare the live result with the single-session `brief`.

**Break it (5m).** Try a topic in the last row of A and “I'll do that” in the first row of B. What context was lost? Would you overlap one row, pass a bounded summary or keep one clerk? **Hint:** `Harness.Relay`. **Stretch:** add a test where an otherwise real quote comes from the *other* worker's chunk. Reject it.

## E · One repair, one user correction · 25 minutes

**Build (12m).** Implement `Student.Verify`. The supplied draft is attempt one. Check cancellation, then accept an exact citation or a complete abstention. For a mismatched quote/time call `repair(reason)` **once**. If still invalid, throw `InvalidDataException` to request review. Don't retry a login error, a valid abstention, or a cancellation. `dotnet $dll my-check E` after rebuilding exercises accept, abstain, repair and exhausted paths.

**Teach a preference (8m).** Run `rehearse`, `remember clock`, `rehearse` in separate processes, then `forget` and `rehearse` again. The clerk in this command is **scripted** (invalid first, grounded second). Inspect `Memory` in `Harness.cs`. Add a third allowed display choice, e.g. `verbose` → `19 seconds`. Persist only the selected value, not quoted rows. Write a check that a changed display leaves `Evidence` untouched. Reject unrecognized preference text.

**Discuss (5m).** Why isn't this model training? Try `dotnet $dll remember-owner Bo` then `dotnet $dll mine`: the application retrieves only Bo's comments before the model interprets them. His offer at 37s is conditional; at 74s he agrees to add a Linux smoke test. Switch author, compare, then `forget`. What would you isolate by user if you shipped this as a service? **Hint:** `Harness.Verify`. **Stretch:** try a cancellation before repair; the fake clerk should observe no call.

## F · Implement a four-step YAML workflow · 40 minutes

**Build (15m).** Open `kit/score.yaml`, `MiniScore.cs` and `Student.Order`. The YAML loader and handlers are provided so you can finish in class. Write the planner: exactly one each of `Read`, `Prompt`, `Verify`, `Render`, unique nonblank names, one uninterrupted dependency chain, only `plain`, `guided` or `glossary` profiles on `Prompt`. The first step has no dependency. Return steps in executable order; reject invalid input **before** dispatch with `InvalidDataException`. The YAML author may rename/reorder entries. Don't deserialize a command string and run it.

**Check (8m).** `dotnet build agent`; `dotnet $dll my-check F`. Reverse the order of the four entries in a copy and run `dotnet $dll my-rehearse path/to/copy.yaml` (your planner and verifier, scripted clerk). A backward dependency, unknown handler or duplicate must fail without a model call. Run `dotnet $dll my-score` with the live clerk and `my-axii score` on `kit/public-brief.json` as in C. That mixed task wires together **your** counter, planner and verifier. If joining late, use the reference `Evidence.Count` and `Harness.Verify` as temporary bodies for C/E.

**Compare (10m).** Use the [paired public protocol](AXII.md). Then, if open, submit to the organizer's week-two private phase. The generic public suite and the course's exact `first_commitment` ask are different paths: show a mixed local or organizer-issued run as well as a public-suite grade.

**Peer delivery (7m).** Hand your published application directory, YAML and a public input to another pair. Have them change one profile without editing the application. Show the trace (including whether a skill was actually invoked), the grade and one cost/quality trade-off. **Hint:** `MiniScore.Order`. **Stretch:** set `WORKSHOP_REPAIR_MODEL` to a second enabled, schema-capable catalog ID. `IssueDemo.Run` selects it only when the verifier requests repair. Compare on the same public failures. Or try the [optional public recording](media/README.md).
