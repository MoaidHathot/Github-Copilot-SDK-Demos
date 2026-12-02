---
name: issue-triage
description: Use when extracting an accepted action from supplied issue comments. Return the exact comment and its time.
---

1. **Read issue.** Identify the work being discussed in the supplied thread.
2. **Read comments.** Use the supplied rows in time order and keep their original `startSec` values.
3. **Find owner.** Select the earliest comment where its author personally accepts a future action. A question, a conditional suggestion or a past fix does not qualify.
4. **Verify quote.** Check that the time and the complete comment, including author prefix and punctuation, belong to the same source row.
5. **Format JSON.** Put the original time in `startSec` and the verbatim comment in `quote`. If no one accepted the work, set both to null.
6. **Return result.** Return that single object to the caller. Do not assign or edit the issue.

Example: “Could someone update the example?” has no owner. “Lee: I'll update it.” does.
