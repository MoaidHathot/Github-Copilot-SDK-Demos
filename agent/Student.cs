using Microsoft.Copilot;

// Edit one method per lab. Each lab can start independently; the CLI wires up the supplied adapters.
public static class Student
{
    // A: Register remote Work IQ, create a session and return tomorrow's meetings as JSON.
    // The supplied options handle delegated sign-in and read-only access.
    public static Task<string> Schedule(CopilotClient client, CreateSessionOptions options,
        string endpoint, string date, string zone, CancellationToken ct) => throw Todo("A");

    // B: Get a typed Citation from a fresh session. Check the exact row or a null/null abstention.
    public static Task<Citation> Brief(CopilotClient client, Row[] rows, CancellationToken ct) => throw Todo("B");

    // C: Count every whole-word occurrence in the half-open window; no model needed on this branch.
    public static int Count(Row[] rows, string term, int start, int end) => throw Todo("C");

    // D: Split into <=2 nonempty chunks. Give each clerk ONLY its rows, validate, and join by earliest time.
    public static Task<Citation> Relay(Row[] rows, Clerk clerk, CancellationToken ct) => throw Todo("D");

    // E: The first draft counts as attempt 1. Accept, repair once, or stop for review.
    public static Task<Citation> Verify(Citation draft, Row[] rows, Func<string, Task<Citation>> repair, CancellationToken ct) => throw Todo("E");

    // F: Return an executable plan BEFORE any models run. Reject incomplete, ambiguous or cyclic plans.
    public static Step[] Order(Step[] steps) => throw Todo("F");

    static NotImplementedException Todo(string lab) => new($"Workshop lab {lab}: open agent/Student.cs and LABS.md.");
}
