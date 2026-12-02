---
name: azdo-prs
description: Use the signed-in user's Azure CLI to distinguish PRs awaiting their review from their own PRs worth completing.
---

Call `read_pr_queue` twice: `review` uses `searchCriteria.reviewerId`; `mine` uses `searchCriteria.creatorId`. The tool runs the adjacent `read-pr-queue.ps1`. It gets **my Azure DevOps identity ID** from `/_apis/connectionData`, then queries active PRs in the configured project. This avoids an organization-wide lookup by display name. The underlying CLI read is:

```powershell
az rest --method get --uri "$projectUrl/_apis/git/pullrequests" --resource 499b84ac-1321-427f-aa17-267ca6975798 --uri-parameters 'api-version=7.1' 'searchCriteria.status=active' "searchCriteria.reviewerId=$myId" '$top=21'
```

- **Review:** `myVote = 0` means I haven't voted. `10` and `5` are approvals; `-5` is waiting for the author; `-10` is rejected. Separate drafts and PRs I've already reviewed from ones awaiting me.
- **Mine:** report possible merge candidates only for non-drafts with `mergeStatus = succeeded`, no negative reviewer votes, all required reviewers approving, and a successful policy read with every blocking policy approved or not applicable. A clean merge calculation alone is not a green build. Mention auto-complete if it is already set. Recommend a final check on the linked PR; never vote, complete or merge it.
- Quote the PR number and link. Keep a tool error or an unread policy **unknown**, not clear. `more = true` means only the first 20 were inspected. Both queues are a **current snapshot**, even when preparing a brief for another date.
