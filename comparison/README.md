# Demo: summarize every open Dumpify issue

```console
dotnet run --file comparison/Compare.cs
dotnet run --file comparison/Compare.cs -- --json
```

Both routes use **`gpt-6.2-astra` (Astra 6.2)** with **no reasoning-effort override**. Both independently retrieve the current [open Dumpify issues](https://github.com/MoaidHathot/Dumpify/issues). There is no input file, saved issue export or shared prefetch. The terminal runs both routes in parallel and shows actual GitHub tool/HTTP activity, both JSON reports and a final comparison table. `--json` sends progress to stderr and writes one report containing both routes to stdout.

- **`RunCliAsync`:** one `copilot -p` request, with the repo and task but no issue contents. The CLI has the built-in GitHub `list_issues` and `issue_read` tools and permission to use those reads. It decides when to list, page and read each comment thread. The program listens to the CLI's actual JSONL events and checks that the issue list and each reported comment thread were read successfully.
- **`RunSdkAsync`:** `HttpClient` calls `GET /repos/MoaidHathot/Dumpify/issues?state=open`, pages through results and removes PRs. Issue records contain a comment **count**, not the discussion. C# fetches `/issues/{number}/comments` for each issue (four concurrent requests maximum, with pagination), then sends the bodies, state and discussions in **one** structured summarization turn. No model call is needed if there are no open issues.
- **Output:** one entry per issue: `number`, the original `title`, one-sentence `requestSummary`, and one-sentence `statusSummary`. Compare the numbers/titles first. Then spot-check the prose: a proposed fix, a merged change and a published release are different claims. An unchanged GitHub state alone doesn't tell that story.

## Live rehearsal · 1 December 2026

| Pair | Route | Open issues | Comment threads read | Wall time | Input tokens | Output tokens |
|---|---|---:|---:|---:|---:|---:|
| 1 | Copilot CLI · GitHub tools | 9 | 9 | 64.61 s | 26,719 | 2,870 |
| 1 | .NET SDK · REST + one turn | 9 | 9 | 25.14 s | 11,208 | 794 |
| 2 | Copilot CLI · GitHub tools | 9 | 9 | 79.78 s | 26,796 | 3,016 |
| 2 | .NET SDK · REST + one turn | 9 | 9 | 27.55 s | 11,205 | 804 |

The REST route counted **41 comments** in both runs. Both routes covered the same nine issue numbers and titles. For [#30](https://github.com/MoaidHathot/Dumpify/issues/30), both distinguished a shipped prerelease from remaining filter/default-column questions in the first rehearsal. These are individual parallel runs, not medians or semantic accuracy scores. Times include each route's own retrieval, startup, inference and usage collection, but not .NET compilation. Tokens include each route's runtime context.

Prerequisites: a signed-in native `copilot` (`copilot.exe` on Windows), working GitHub MCP read tools and an enabled Astra 6.2 model. Set `COPILOT_CLI_EXECUTABLE` if necessary. The SDK side uses the public **GitHub REST API** for retrieval and **Copilot SDK** for inference. If GitHub is rate-limited, a tool is unavailable, or Astra is not enabled, inspect the reported failure; no snapshot or substitute model is used. CLI usage is collected in a temporary usage-only file, removed on exit; the application does not save GitHub issues or comments to disk.
