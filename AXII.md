# AXII competition: issue triage

**Goal:** answer questions about a supplied issue thread. AXII's `timestamped-transcript` source format is just `{rows:[{startSec,text}]}`; here it contains issue comments with elapsed seconds. The core phases require no recordings, Graph permissions or private repositories. “Private ranked source” means a **new fictional thread withheld from teams until assignment**, not confidential company data. The optional [recording stage](media/README.md) has a public source and an offline copy of the captions and frame.

## The interface to project

1. AXII starts the agent command with `AXII_TASK` JSON (also `AXII_TASK_FILE`), `AXII_TASK_ID`, and `AXII_DEADLINE_SEC`. Inspect `asks[].question`, each ask's **own** `given` and `output`, optional `source`, `pointer`, `rules` and `output.template`.
2. Read `source.url` for `{ "rows": [{"startSec":19,"text":"…"}] }` or the assigned `source.file` on a local run/final. Our agent restricts URL reads to `WORKSHOP_PORTAL` and file reads to `WORKSHOP_SOURCE_ROOT` or the built-in kit. Never send a team token to a source. The program doesn't need the grader's key.
3. Before the deadline, emit **one JSON object on stdout**, use `task_id` in the answer, send progress to stderr, exit. Build **before** AXII starts the clock. A prose-wrapped object can be extracted but loses the clean-output check.
4. On measured runs AXII collects the inherited runtime telemetry and event logs, including tokens, model/tool calls, MCP servers/tools, skill use, time and model-weighted cost. Let AXII configure its channels. A pure C# count may have no model telemetry; don't call a model just to light up a metric. Quality, verification and efficiency eligibility are distinct. See the event's published thresholds, currently visible categories and attempt cap.

## Participant commands

After [installing the organizer's tarball locally](SETUP.md), from the course directory:

```powershell
$dll = 'agent/bin/Debug/net10.0/Agent.dll'
dotnet build agent
npx --no-install axii doctor
npx --no-install axii join Blue
npx --no-install axii task --level L1
$env:WORKSHOP_PORTAL = Read-Host 'Organizer portal origin'

# Versioned public learning cases; no ranked attempts. Instructor: replace my-axii with axii.
npx --no-install axii practice --suite --level L1 --max-cases 3 -- dotnet $dll my-axii

# Replay a particular PUBLIC case (ID from the suite JSON report).
# npx --no-install axii run --level L1 --case <public-case-id> -- dotnet $dll my-axii

# Matched comparison. --measure is needed for measured cost; cap stops BETWEEN cases.
npx --no-install axii compare --suite --level L2 --max-cases 3 --measure --budget-usd 0.25 `
  --before "dotnet $dll axii baseline" --after "dotnet $dll my-axii"
```

`axii run --level L1 -- …` is also public practice, but the default **legacy L1 task** can point to calendar/Teams and require tools this transcript-only lab does not have. Use `practice --suite` or `run --case` to select the self-contained worked examples. Generic public lessons often use `practice_value` for different shapes: don't switch on a remembered answer or assume that ID always means “count.”

**Only when invited to rank:** read the team credential privately; the portal URL is not a credential. For PowerShell 7:

```powershell
$env:AXII_SUBMIT_TOKEN = Read-Host 'Private team credential' -MaskInput
npx --no-install axii run --level L2 --submit -- dotnet $dll my-axii
npx --no-install axii status --level L2
# Upload failure? Retry the SAME recorded run, using the runId from AXII, not a fresh draw:
# npx --no-install axii submit <runId>
Remove-Item Env:AXII_SUBMIT_TOKEN
```

Week two substitutes `my-axii score` and the announced phase/challenge. `--submit` draws a private team-bound assignment and counts toward the phase cap, even if the run is abandoned. The board is at the event origin `/` or `/c/<challenge>/`; `/me` shows private progress. Never hard-code values, share ranked assignments or use prior submissions as an answer store. Within-run indexing is fine. If data are insufficient, return `null` on a nullable ask; don't invent a timestamp.

## Stage cards (organizer)

These are workshop designs. The checked-out AXII default has **L1 public practice** and **L2 waiting for new private questions/sources**. There is no preconfigured ranked L3. Use a second challenge with its own L2 for week two, or explicitly create and publish further phases. Slide numbers printed in a recording are not frame numbers.

| Stage | What teams build / fresh task | How to grade / what to reveal |
|---|---|---|
| **Public practice · local + L1** (week 1 core) | Parse an envelope; count whole words inside `[start_sec,end_sec)`. Include a repeated word, a hyphenated near-match and an endpoint. Run public learning cases. | Local: exact object and clean stdout. Portal: public worked-example grade with source explanation; never rank. |
| **Issue ownership · L2** (week 1 core if opened) | Same adapter, *new* fictional issue comments. A derived term count and a semantic nullable ask: first person to commit, or full first commitment row. | Use **Calculate from a transcript** (numeric) + **Different answer per source** (nullable text). Suggested equal weights. Reveal quality first, eligible token economy second. |
| **Validated issue summary · week 2 L2** | Fresh sources; question ID `first_commitment`: “Return the full text of the earliest comment with an explicit personal commitment, including its author prefix, or null.” Add the derived count. The YAML route verifies citations before returning the quote. | Per-source nullable text, plus numeric count. Compare all-model vs scoped route on public cases. Reveal calls, cost and wall time only for eligible runs; peer demo checks the harness and trace, which answer grading alone cannot prove. |
| **Timekeeper · spare phase, 10–15m** | Ask for the second at which that promise is made; separately list distinct speakers with definite actions. | Editor: timestamp (announce full/partial tolerance) + text set (F1); require a source-backed answer. Include a second/private source with a different result. |
| **Freeze frame · spare phase, 15–25m** | Resolve an approved recording pointer, use the words to pick a time, then read the printed number or title on the slide. | Per-source number/title and timestamp tolerance. Quality before speed. Compare frames examined, MCP calls, model calls and wall time. Requires a media adapter; not solved by the base agent. |
| **Handoff editor · spare phase, 10–15m** | Return a two-sentence handoff: quote, time, follow-up, or justified abstention. | Manual rubric: 40% accurate commitment, 30% cited evidence, 30% correctly handles missing ownership. Blind-review pending is not failure. |

### Set up the board before teaching

**One-command local pilot:** from the course directory, `dotnet build agent`, then `node checks/axii-rehearsal.mjs W:/Github/axii` (substitute your checkout). This starts a disposable loopback portal, issues a real public transcript case, runs the built DLL with AXII, prints the server's practice grade, and removes the rehearsal state. Add `--live` to grade a second, model-backed text question using the current Copilot login. No team enrollment or active event is needed for this pilot.

- Use a **dedicated event/rehearsal challenge**, not a live team's existing event. From the AXII checkout see `server/README.md` (portal, Event, Teams) and `PARTICIPANTS.md` (current CLI contract). To run a loopback rehearsal, provide fresh `AXII_ADMIN_TOKEN` and `AXII_SUBMIT_TOKEN` in the organizer shell, select a **new** `AXII_DATA_DIR`, and run `node server/src/server.mjs`. The default loopback board is `http://localhost:4600/` and console `/admin`. A room of laptops needs the organizer's reachable HTTPS deployment.
- Pack a participant build from the AXII checkout with `node scripts/pack-challenge.mjs --server <portal-origin> --token <shared-practice-credential> --name "Session Detective" --version 0.4.0-workshop.1`. Hand out its `.tgz` and participant guide through the event channel. Do not pack admin or ranked credentials. Issue each team its ranked credential privately in **Teams**.
- **Event → L2 → + Question.** Use the question formats in the stage card. When using the capstone, set/confirm the issued ID is **`first_commitment`** (if the editor generates another ID, update the one route in `Detective.cs` to match); ask for the full quote, not the speaker's name alone. Add at least two new timestamped private sources, including a no-promise example. Supply per-source answers only in the private grading fields. For counts, use terms and a window length that produce **varying** answers across available windows.
- **Preview as participant → Test this question → Publish to phase.** Test an exact, wrong, nullable and boundary response as applicable. Check the source URL works on a participant laptop, a noncompeting baseline clears the grade, a broken variant does not, and model-backed runs show telemetry. Choose the attempt cap, reveal sequence and quality threshold explicitly; tell teams before opening the phase. Do not rank the bundled fixtures or variations that reveal the same answers.
- Project the **board**, not the admin console. On submission inspect quality, verification and eligible efficiency columns. Keep actual prompt/response evidence, team credentials and source keys off-screen. If an upload failed, use the same run ID. If the board is down, continue on local fixtures; don't backfill fake ranks.

### Optional Replay track · captions and frames

Use the [28-minute FOSDEM case](media/README.md) for a shared practice run: all attendees have the full captions and the same frame at 03:18. Adapted from `raindrop-video-session-processor.yaml`: start with text, then seek at most two frames. For a ranked visual stage, prepare separate cleared material; the public practice answer is already documented.

1. **Captions first.** For an organizer-owned YouTube clip with captions, or an authorized exported Teams/SharePoint/Stream transcript, normalize start times to seconds and map speaker/text to `rows`. With [Zakira.Replay](https://github.com/MoaidHathot/Zakira.Replay), try `zakira-replay transcribe <approved-url-or-file> --output-format json`; inspect `transcriptPath` and warnings. For Teams/Stream use the participant's permitted recording/transcript or the organizer's local copy. Don't assume every Teams recording has a transcript or that a sharing URL grants download rights.
2. **Seek, don't sample the entire talk.** Search for a cue such as “on this slide.” On an approved local clip: `zakira-replay frames workshop.mp4 --at 00:19 --output-format json`. Check the captured time against the cue. A transition may require one additional frame; cap the investigation at two. A prepared pair of frames and timestamped rows works when media tools or access fail.
3. **Choose the cheapest sufficient reader.** Try OCR for printed text. For an actual visual question, opt into a model with image input, attach just the selected frame via the SDK's `MessageOptions.Attachments`, and ask for the value plus its evidence time. If unsupported or absent, abstain; don't answer a visual question from the title of a video. Compare against the private labeled frame.
4. **Only then connect the source adapter.** An authorized web clip or M365 recording → caption/seek capability → cited text/image → validated AXII answer. Optionally expose just the needed Replay MCP tools (`zakira-replay mcp serve`) to the seek step. Keep access for the render/count steps empty. Preflight media dependencies (`zakira-replay doctor`), captions, consent and allowed model use before advertising this phase.
