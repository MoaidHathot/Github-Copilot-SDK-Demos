# Microsoft Copilot SDK workshop

Build one C# console app that answers questions about your files. Do the exercises in order. Keep using the same app and the same folder of files.

**Example code:** <https://github.com/MoaidHathot/Github-Copilot-SDK-Demos>

Before class, install the .NET 10 SDK and the GitHub Copilot CLI. Sign in with `copilot login`. For exercises 2 and 3, your account also needs access to a decision model. See the [setup guide](../SETUP.md) if you need help.

1. [List files with a custom tool](01-list-files/README.md) — give Copilot a tool called `list_files`.
2. [Score the file names](02-score-file-names/README.md) — use a decision model to find names that match a question.
3. [Answer from the files](03-answer-from-files/README.md) — read the files that scored above 3 and use their text to answer.
