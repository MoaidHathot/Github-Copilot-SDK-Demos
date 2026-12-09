# Hands-on exercises

**[05–08 · Build a personal search agent](PersonalSearch.md)** — start with one sourced answer, add corporate research tools, then teach a fresh session to recall a project or a preferred procedure. Includes a synthetic practice path.

**[09–11 · Corporate search with Astra 6.2](CorpSearch.md)** — enter your own question and get a cited answer at high reasoning effort. Compare sequential MCP searches, Fleet workers per source, and a separate Astra session that answers from the workers’ tool results.

## Work IQ with typed JSON responses

Each exercise has a local and a remote version with the same prompt, C# response type, and JSON output. Run the commands from the repository root with .NET 10 or later. Use `copilot login` for the model and a Work IQ–enabled Microsoft 365 account for the meeting data. If needed, set `WORKSHOP_MODEL` to an available model that supports structured output.

- **Local (stdio):** [Local starter](../Demo/02_Tools/05_LocalMcp_WorkIQ.cs). Install Node.js/npm on `PATH`. For first-time setup, review and accept the CLI license with `npx -y @microsoft/workiq@1.0.1 accept-eula`, then sign in with `npx -y @microsoft/workiq@1.0.1 auth login`.
- **Remote (HTTP):** [Remote starter](../Demo/02_Tools/04_RemoteMCP_WorkIQ.cs). The SDK connects to `https://workiq.svc.cloud.microsoft/mcp` and opens your default browser for Microsoft 365 sign-in when required. Node.js and the local Work IQ CLI are not required.

## 1. What's on my calendar tomorrow? · 20 minutes

1. Run the starter for your chosen transport and check the plain-text list against tomorrow's calendar:
   ```powershell
   dotnet run --file Demo/02_Tools/05_LocalMcp_WorkIQ.cs       # local
   dotnet run --file Demo/02_Tools/04_RemoteMCP_WorkIQ.cs      # or remote
   ```
2. In your own copy, define a `Meeting` record with `Start`, `End`, and `Subject`, and a `CalendarResponse` record containing the meetings. Ask for tomorrow in your local time zone, earliest meeting first. Use `SendAndWaitAsync<CalendarResponse>` so the SDK derives the JSON schema from your records and returns a C# object. Serialize that object with `JsonSerializer` using camel-case names.
3. Compare with the [local solution](01_TomorrowsCalendar.cs) or [remote solution](04_TomorrowsCalendar_Remote.cs):
   ```powershell
   dotnet run --file Exercises/01_TomorrowsCalendar.cs         # local
   dotnet run --file Exercises/04_TomorrowsCalendar_Remote.cs  # or remote
   ```

**Check:** Each meeting has `start`, `end`, and `subject`. Compare one against your calendar and check the order. A verified free day has `"meetings": []`; an unreadable calendar has `"meetings": null` and an explanation in `missing`.

## 2. Summarize your last recorded meeting

1. Keep your chosen MCP setup. Replace the prompt: **Find the most recent meeting I attended that was recorded. Give me its title, date, and recording link. Using its transcript or recap, summarize the discussion, decisions, and next steps.**
2. Define `RecordedMeetingResponse` for those fields and switch the call to `SendAndWaitAsync<RecordedMeetingResponse>`. Add a `SourceCheck` record with one point, its supporting quote, and where to find it. Allow unavailable fields to be `null` and use `missing` to explain why.
3. Compare with the [local solution](03_LastRecordedMeeting.cs) or [remote solution](02_LastRecordedMeeting_Remote.cs):
   ```powershell
   dotnet run --file Exercises/03_LastRecordedMeeting.cs         # local
   dotnet run --file Exercises/02_LastRecordedMeeting_Remote.cs  # or remote
   ```

After sign-in, the app calls Work IQ's question tool **once** for the recording and its supporting evidence. The lookup timeout defaults to four minutes; for a slower tenant, set `$env:WORKSHOP_MEETING_SEARCH_SECONDS = '360'` before running. Copilot then has one minute to format that result as typed JSON with tools disabled. If the single lookup returns partial evidence, `missing` explains the gaps. Progress goes to stderr, so stdout can be piped to `ConvertFrom-Json`. If a deadline expires, the exercise attempts to abort and exits with a nonzero status.

**Check:** Open the recording's transcript or meeting recap. Find `sourceCheck.quote` and verify that it supports `sourceCheck.point`. If the recording can't be found or neither source can be read, check that `missing` says so and the response does not invent a summary or decisions.
