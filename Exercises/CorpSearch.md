# Search your corporate sources with Astra 6.2

Run from the repository root with .NET 10+, `copilot login`, and access to `gpt-6.2-astra`. All three standalone files use **high** reasoning effort. Pass your search as arguments, or omit the arguments and type a sentence at `Search for:`.

```powershell
dotnet run .\Exercises\09_CorpSearch.cs
dotnet run .\Exercises\09_CorpSearch.cs -- "How do I connect to the Engineering Hub MCP server?"
dotnet run .\Exercises\10_CorpSearch_Fleet.cs -- "How do I connect to the Engineering Hub MCP server?"
dotnet run .\Exercises\11_CorpSearch_Frontier.cs -- "How do I connect to the Engineering Hub MCP server?"
```

| File | How it answers your question |
|---|---|
| [09 · Corporate search](09_CorpSearch.cs) | One session searches each MCP in turn, then answers from the tool results in its conversation. |
| [10 · Fleet](10_CorpSearch_Fleet.cs) | Fleet sends the same question to a worker per MCP. After the workers finish, the coordinator gives one cited answer. |
| [11 · Frontier](11_CorpSearch_Frontier.cs) | A separate Astra session answers from the returned tool evidence, citations and errors. For large results, Fleet first condenses the workers’ findings into a cited digest. |

`[TOOL]` on stderr shows actual calls. The exercises request every configured read tool, including follow-up reads using IDs returned by the searches. They make a second pass for tools that weren't called. If a tool still has no successful result, `[GAP]` names it and the program returns a nonzero exit code alongside the partial answer. A successful search with no matches is different from a failed lookup.

## Connect the MCPs

- **Work IQ and Agent 365:** set `CORP_TENANT_ID`, `VSCODE_CLIENT_ID` and `VSCODE_AUDIENCE` for your tenant, as in the [connection table](PersonalSearch.md#connect-live-sources). Complete delegated browser sign-in when prompted. The configured sources are Work IQ, Calendar, Mail, Teams, Me and M365 Copilot.
- **Engineering Hub:** the [official server](https://eng.ms/docs/help/copilotinfo/mcp) is configured at `https://mcp.eng.ms` with `search`, `fetch` and `get_source_link`. Use your corporate account on corpnet, VPN or Global Secure Access. It uses the configured public client and EngHub’s `access_as_user` scope. If your environment needs a different client or transport, the existing `ENGHUB_CLIENT_ID`, `ENGHUB_MCP_SCOPES`, `ENGHUB_MCP_URL` or `ENGHUB_MCP_COMMAND` / `ENGHUB_MCP_ARGS`, and `ENGHUB_MCP_TOOLS` overrides are supported.
- **Microsoft Learn (optional):** set `WORKSHOP_LEARN_TOPIC` to a public documentation topic. Only that topic is sent to Learn.

To see the configured tool names without signing in or running a search:

```powershell
dotnet run .\Exercises\09_CorpSearch.cs -- --sources
```
