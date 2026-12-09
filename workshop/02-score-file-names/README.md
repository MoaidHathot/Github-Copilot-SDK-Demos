# Exercise 2: Score the file names

**Goal:** Continue your [app from exercise 1](../01-list-files/README.md). Use a Microsoft Copilot SDK decision model to score how well each file name matches a question.

**Example code:** <https://github.com/MoaidHathot/Github-Copilot-SDK-Demos>

## Add scoring

1. Start with this question: **“What time does the workshop start, and in which room?”** Store it in a variable so you can change it later.
2. Follow the client setup in the [SDK scoring example](../../Demo/10_decision/02_AssessEvidence.cs). It turns on `DECISIONS_API` and picks a decision model your account can use.
3. Call `ListFiles()`. For **each** path, get just the file name with `Path.GetFileName(path)`. Give the decision model two things: the question and that file name. Keep the full path in your app. Do not read the file yet.
4. Call `client.Rpc.Decisions.AskAsync` with a `DecisionQuestionScore`. Ask: **“Based on its name, how likely is this file to help answer any part of the question?”** Give it these six levels, in order:

   | Label | Meaning |
   | --- | --- |
   | `0` | The name is unrelated. |
   | `1` | Very unlikely to help. |
   | `2` | Unlikely to help. |
   | `3` | Might help. |
   | `4` | Likely to help. |
   | `5` | The name is a direct match. |

5. Use the level the model chose (`DecisionAnswerScore.Level`) as your score. Turn its label into a whole number. Save the original path and the score together, and print one line per file.

**Try it:** Run `dotnet run`. You should see three paths, each with a score from 0 to 5. The time and room files should score higher than the lunch menu. Change the question to **“What is for lunch?”** and run it again. Which file scores highest now?

Next: [Answer from the files](../03-answer-from-files/README.md).
