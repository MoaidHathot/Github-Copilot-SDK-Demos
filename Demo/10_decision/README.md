# Decision models: choose, check, score

Use a decision model when your program needs a fixed answer shape rather than a chat reply. These standalone demos call the experimental `client.Rpc.Decisions` API in SDK 2.0.4 directly. No conversation or MCP server is needed.

```powershell
dotnet run --file Demo/10_decision/00_DecisionCatalog.cs
dotnet run --file Demo/10_decision/01_RouteRequest.cs -- 'The install guide points to the retired package.'
dotnet run --file Demo/10_decision/02_AssessEvidence.cs
```

1. [List](00_DecisionCatalog.cs) prints the **decision** IDs available to this account. The spawned runtime opts into `DECISIONS_API` while preserving other flags. This doesn't grant model access.
2. [Route](01_RouteRequest.cs) asks a named choice question. C# maps the returned value to a queue, routing ties/refusals to manual review. Compare the catalog model and the backend-reported upstream model.
3. [Assess](02_AssessEvidence.cs) asks a boolean question (“is an owner named?”) and an ordered score question (“how ready is this launch?”) over the **same input in one call**. `Probability` is the model's estimate of a yes answer. `Score` is the expected zero-based level position, not a percent chance of success. Try supplying evidence in which all release criteria are met.

Both inference demos use the first advertised decision model unless you set `WORKSHOP_DECISION_MODEL` to a listed ID. They never substitute a chat model. See [DECISIONS.md](../../DECISIONS.md) for a recorded example if your account has no decision route.
