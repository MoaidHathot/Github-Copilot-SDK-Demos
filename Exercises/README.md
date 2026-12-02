# Hands-on exercises: Work IQ with typed JSON responses

Start from [05_LocalMcp_WorkIQ.cs](../Demo/02_Tools/05_LocalMcp_WorkIQ.cs). The SDK launches the Work IQ CLI as a **local MCP server over stdio**. Both exercises use that same configuration; the prompt and the C# response type are what change.

Run the commands from the repository root with .NET 10 or later and Node.js/npm on `PATH`. Use `copilot login` for the model. For first-time Work IQ setup, review and accept the CLI license with `npx -y @microsoft/workiq@1.0.1 accept-eula`, then sign in with `npx -y @microsoft/workiq@1.0.1 auth login` using a Work IQ–enabled Microsoft 365 account. If needed, set `WORKSHOP_MODEL` to an available model that supports structured output.

## 1. What's on my calendar tomorrow? · 20 minutes

1. Run the starter and check the plain-text list against tomorrow's calendar:
   ```powershell
   dotnet run --file Demo/02_Tools/05_LocalMcp_WorkIQ.cs
   ```
2. In your own copy, define a `Meeting` record with `Start`, `End`, and `Subject`, and a `CalendarResponse` record containing the meetings. Ask for tomorrow in your local time zone, earliest meeting first. Use `SendAndWaitAsync<CalendarResponse>` so the SDK derives the JSON schema from your records and returns a C# object. Serialize that object with `JsonSerializer` using camel-case names.
3. Compare with the [runnable solution](01_TomorrowsCalendar.cs):
   ```powershell
   dotnet run --file Exercises/01_TomorrowsCalendar.cs
   ```

**Check:** Each meeting has `start`, `end`, and `subject`. Compare one against your calendar and check the order. A verified free day has `"meetings": []`; an unreadable calendar has `"meetings": null` and an explanation in `missing`.

## 2. Summarize your last recorded meeting

1. Keep the local MCP setup. Replace the prompt: **Find the most recent meeting I attended that was recorded. Give me its title, date, and recording link. Using its transcript or recap, summarize the discussion, decisions, and next steps.**
2. Define `RecordedMeetingResponse` for those fields and switch the call to `SendAndWaitAsync<RecordedMeetingResponse>`. Add a `SourceCheck` record with one point, its supporting quote, and where to find it. Allow unavailable fields to be `null` and use `missing` to explain why.
3. Compare with the [runnable solution](02_LastRecordedMeeting.cs):
   ```powershell
   dotnet run --file Exercises/02_LastRecordedMeeting.cs
   ```

**Check:** Open the recording's transcript or meeting recap. Find `sourceCheck.quote` and verify that it supports `sourceCheck.point`. If the recording can't be found or neither source can be read, check that `missing` says so and the response does not invent a summary or decisions.
