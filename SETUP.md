# Before class · from a clean laptop to one turn

Use a working copy of [Github-Copilot-SDK-Demos](https://github.com/MoaidHathot/Github-Copilot-SDK-Demos). Run demo/lab commands from its root (containing `comparison/`, `examples/`, `kit/` and `agent/`). Examples below use PowerShell 7; on bash use `export NAME=value` and `dll=agent/bin/Debug/net10.0/Agent.dll`. The demos themselves need no PowerShell launcher.

## Install two different things

1. Install the **[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)** (not just the runtime) and **Node 22.22+**; a supported LTS that meets that minimum works. Check `dotnet --list-sdks`, `dotnet --list-runtimes`, `node --version`, `npm --version`. AXII alone needs Node 20+, the npm-distributed Copilot CLI needs 22+, and this pinned Slidev needs 22.22+.
2. **Interactive GitHub Copilot CLI:** choose *one* installation channel. With npm, `npm install -g @github/copilot@latest` installs or updates stable. On Windows, `winget install GitHub.Copilot` / `winget upgrade GitHub.Copilot`; a CLI-managed installation also supports `copilot update`. Check `copilot --version`. Do not substitute `gh copilot` for the standalone `copilot` executable.
3. Use `copilot login` (or `/login` in `copilot`) with the corporate account that has a Copilot seat. In an empty workshop folder, ask one tiny question. The organizer should confirm CLI/model policy and available credits with the tenant admin **before** the event. Never paste a token into source, slides or chat.
4. **SDK for your app:** the `#:package` directives and `dotnet build agent` restore `Microsoft.Copilot.SDK` **2.0.4** and its matching runtime **1.0.117**. Warm the packages/runtime before class. Slide 16 requires the native Copilot CLI, working built-in GitHub issue reads, live public REST access and `gpt-6.2-astra`; it leaves reasoning effort at its default. For Lab A, complete the Work IQ preflight below or use its practice path.

```powershell
dotnet build agent
$dll = 'agent/bin/Debug/net10.0/Agent.dll'
dotnet $dll check
dotnet $dll rehearse
$catalog = dotnet $dll models | ConvertFrom-Json
$catalog | Select-Object id                       # catalog for THIS account
# Optional: set this to a real schema-capable ID from the catalog, before the next command
# $env:WORKSHOP_MODEL = '...'
dotnet $dll brief                                  # expect 19 + Ada's exact row
dotnet $dll brief kit/issue-unassigned.json        # expect two nulls
dotnet $dll decision-models                        # separate experimental decision catalog
dotnet $dll decision                               # instructor: check the returned upstreamModel
```

**First turn (slide 18).** Run the entire file shown on screen: `dotnet run --file examples/FirstTurn.cs`. [FirstTurn.cs](examples/FirstTurn.cs) selects the required `CopilotClientMode.CodingAgent` and passes `new()` to `CreateSessionAsync`. The SDK uses the default in-process transport and logged-in account. If its saved model is retired, choose an enabled model with `/model` in Copilot CLI or set `$env:COPILOT_MODEL` to an enabled catalog ID in the workshop terminal. For example, `gpt-6-luna` worked in rehearsal. `WORKSHOP_MODEL` is the separate setting for later samples.

**What is spawned stdio?** `RuntimeConnection.ForSpawnedStdio(...)` starts a separate runtime process and exchanges JSON-RPC over the child's standard input/output. The lab executable chooses it and `.workshop/runtime/`: `CodingAgent` for the full Work IQ catalog, `Empty` for the explicitly scoped issue workflows. These are application choices, not prerequisites for the first turn.

**Inputs:** B–F use `kit/issue.json` and `kit/issue-unassigned.json`. A needs a calendar or its explicitly synthetic substitute. No recording or private GitHub issue permission is needed. The [optional video exercise](media/README.md) includes captions and a frame.

## Work IQ for Lab A

**Organizer, before class:** arrange a training tenant (or participants' approved tenants) with [Work IQ enabled](https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/work-iq/enable-work-iq), licensed Microsoft 365 mailboxes and a permitted Copilot model for calendar data. Register a **public desktop client** in Entra with the `http://localhost` redirect URI. Have the administrator consent to the Work IQ API **delegated `WorkIQ.Read`** permission and allow the calendar path under tenant policy. Distribute the tenant ID and public application/client ID, **not a client secret**. Preflight with a volunteer's own account on a private screen. The [permissions reference](https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/work-iq/permissions) distinguishes Work IQ scopes from Graph permissions.

**Attendee:** GitHub Copilot sign-in authorizes the model; a separate Entra browser sign-in authorizes Work IQ on your behalf. The supplied callback obtains a short-lived token for `api://workiq.svc.cloud.microsoft/WorkIQ.Read` and hands it to the SDK for the configured official endpoint only. No token-copying or local Work IQ CLI is required. Calendar subjects are sent to the configured model; use the practice server if your tenant doesn't allow that.

```powershell
$env:WORKIQ_TENANT_ID = Read-Host 'Organizer-provided tenant ID'
$env:WORKIQ_CLIENT_ID = Read-Host 'Organizer-provided public client ID'
dotnet $dll schedule --plan      # display tomorrow's date and zone; no data access
dotnet $dll schedule             # instructor reference: tomorrow's meetings as JSON
```

Work IQ is a **remote HTTP MCP** at `https://workiq.svc.cloud.microsoft/mcp`. Microsoft's [CLI quickstart](https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/work-iq/mcp/quickstart/github-copilot-cli) also documents the first-party plugin; installing it is not a substitute for implementing the session configuration in this SDK lab. If consent, service access or a mailbox is unavailable, use `node checks/calendar-fixture.mjs` and `dotnet $dll schedule --practice`. It needs no tenant access and is explicitly labeled synthetic. Never rank calendar data in AXII.

**Optional distribution reference:** `dotnet publish agent -c Release -o .workshop/publish`. Give the recipient the **whole** publish directory for their platform; the app, libraries, Copilot runtime and fixtures travel together. From the course directory run `dotnet .workshop/publish/Agent.dll brief kit/issue.json`; from the published folder simply run `dotnet Agent.dll brief` to use the bundled fixture. Recipients need a compatible .NET runtime and their own authorized Copilot identity.

### Refresh versions for a later edition

The user-facing CLI and the project's NuGet reference are updated separately. On a rehearsal branch:

```powershell
npm view @github/copilot version                  # latest stable in the configured registry
npm install -g @github/copilot@latest             # if npm owns this installation
copilot --version
dotnet list agent/Agent.csproj package --outdated
dotnet add agent/Agent.csproj package Microsoft.Copilot.SDK   # latest stable from configured feeds
dotnet list agent/Agent.csproj package
dotnet build agent
npm run check
```

If the package changes, update the `#:package` directives in the standalone demos as well. Run the first turn, live comparison, practice calendar, tool allow/deny and session resume examples before teaching. Older samples use different 1.x APIs. Reference: [official pinned .NET SDK](https://github.com/microsoft/copilot-sdk/tree/v2.0.4/dotnet).

## Install the event CLI (for AXII labs)

Use **the organizer-provided participant tarball or private feed specification**, not an arbitrary public package with the same name. Example with the event `.tgz`, from the course directory after any `npm ci`:

```powershell
$tgz = Read-Host 'Full path to the participant .tgz'
npm install --no-save --package-lock=false "$tgz"
npx --no-install axii doctor
npx --no-install axii join Blue                  # replace Blue with your team
npx --no-install axii task
$env:WORKSHOP_PORTAL = Read-Host 'Organizer portal origin, e.g. https://portal.example'
```

`npx --no-install` resolves the installed local binary; don't allow npx to fetch a different `axii`. The packed CLI knows its server and public practice credential. `WORKSHOP_PORTAL` is our **agent's** allowed transcript origin; AXII strips its own credentials from the child. Use the organizer's HTTPS origin (loopback HTTP for rehearsal). If using an organizer-run final with `source.file`, set `WORKSHOP_SOURCE_ROOT` to the mounted input directory; for local fixtures it defaults to the built `kit/`. Use `--submit` only with the private team credential and an open ranked phase. Full commands and rules: [AXII.md](AXII.md).

## Common preflight failures

| Symptom | First check | Keep the workshop moving |
|---|---|---|
| Build can't restore/download runtime | SDK installed? Approved feeds/release mirror reachable? Package and runtime pins match? | Use a prebuilt folder for **that OS/architecture**; fix the feed before editing live code. |
| CLI login works, model or structured format rejected | Inspect `models`, tenant policy and model's schema support. SDK is using a matching runtime. | Pair with a working seat; use `rehearse`/`check` for control-flow work. Never interpret an auth error as “no promise.” |
| Tool appears but glossary lookup is refused | Look at the actual `permission:` event and managed policy; verify Node on PATH and `kit/glossary.mjs` in build output. | Show the MCP protocol test and glossary source; don't switch to blanket approval. |
| Local result good, AXII says dirty/missing | Run the compiled DLL; no `dotnet build`/debug printing on stdout. Echo this task ID. | Set `AXII_TASK_FILE=kit/public-count.json` for a standalone rehearsal; remove it afterward. |
| Portal/Teams/vision unavailable | Public typed fixtures and scripted clerk are bundled. | Run C/D/E/F locally; record unmeasured cost as unknown. Return to the live board when available. |
