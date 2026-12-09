# Exercise 3: Answer from the files

**Goal:** Continue your [app from exercise 2](../02-score-file-names/README.md). Build a Microsoft Copilot SDK agent that answers a user's question using the text in the selected files.

**Example code:** <https://github.com/MoaidHathot/Github-Copilot-SDK-Demos>

## Build the answer agent

1. Replace the fixed question with one from the user. Read it from the command-line arguments (`args`) or ask the user to type it with `Console.ReadLine()`.
2. Run `ListFiles()` and score every file name against that question. Keep **all files where `score > 3`**. That means 4 or 5. Leave out a file that scores exactly 3.
3. For each file you kept, use its saved path to read its text with `File.ReadAllText(path)`. Put the file name and its text together in one message. This collection of file texts is the agent's **context**.
4. If no file scored above 3, print **“I can't find the answer in these files.”** Otherwise, start a fresh Copilot session for the answer agent. Send it the user's question and the context with this instruction:

   > Answer using only the file text. Name the files you used. If the text does not give the answer, say “I can't find the answer in these files.”

5. Print the agent's reply. The [first SDK turn example](../../examples/FirstTurn.cs) shows how to send a message with `SendAndWaitAsync` and print the result.

## Try it

Run the app from your project folder. If you used `Console.ReadLine()`, run `dotnet run` and type the question. If you used `args`, run:

```sh
dotnet run -- "What time does the workshop start, and in which room?"
```

With the files from exercise 1, look for **09:30** from `workshop-time.txt` and **the Cedar Room** from `workshop-room.txt` in the same answer.

Now ask **“How much does the workshop cost?”** None of the files gives a price. Check that the agent says it can't find the answer.
