# Memory across fresh sessions

Run from the repository root. Start with a text file, then replace it with a searchable collection, then let a second agent decide what is worth keeping. Examples share `PERSONAL_SEARCH_HOME` (default `.workshop/personal-search`) with [the exercises](../../Exercises/PersonalSearch.md). Use a separate directory for each attendee.

```powershell
# 00: save one literal note; a different process reads it into a new session.
dotnet run --file Demo/09_memory/00_FileNote.cs -- remember 'My project is Sundial.'
dotnet run --file Demo/09_memory/00_FileNote.cs

# 01: write a structured note; then retrieve by meaning via the read-only MCP.
dotnet tool install --global Zakira.Exchange --version 0.3.1
dotnet run --file Demo/09_memory/01_ZakiraRecall.cs -- seed
dotnet run --file Demo/09_memory/01_ZakiraRecall.cs -- 'What project am I working on?'

# 02: no hand-authored note. A librarian classifies and tags user-provided data after /done (or EOF).
dotnet run --file Demo/09_memory/02_SessionLibrarian.cs -- 'For design reviews I always put open questions first.'
dotnet run --file Demo/09_memory/01_ZakiraRecall.cs -- 'How do I usually structure a design review?'
zakira list --db .workshop/personal-search/memories.db
```

In **00** the file is replaced on each `remember`. In **01** look for `[SAVED]` on first write, `[EXISTS]` on a repeat, and a `search_memories` tool call on recall. In **02**, try a question with no durable fact: the expected result is `[MEMORY] Nothing to save.` Set `WORKSHOP_MEMORY_MODEL` to try a smaller model from your account that supports structured responses; the conversational model stays the same. [Zakira.Exchange 0.3.1](https://www.nuget.org/packages/Zakira.Exchange/0.3.1) includes the embedding model.

Open [01_ZakiraRecall.cs](01_ZakiraRecall.cs) to see the `zakira mcp` configuration, seed operation, and read-only search. [02_SessionLibrarian.cs](02_SessionLibrarian.cs) shows the whole memory lifecycle in one file: user-turn filtering, typed classification, and append-only storage.

## 03 · Chat, exit, remember

[03_MemoryChat.cs](03_MemoryChat.cs) needs no seed, arguments, or global `zakira` installation. Sign in to Copilot and run it with .NET 10+; `dnx` downloads the pinned Zakira.Exchange tool on first use.

```powershell
dotnet run --file Demo/09_memory/03_MemoryChat.cs
```

Say `My project is the Tangerine Timer.` and chat normally. Enter `/exit` (EOF also works). The app closes the read-only chat, waits for a separate librarian to select and tag reusable user statements, and writes the grounded notes to `memories.db` through the append-only MCP. Now run **the same command** and ask `What is my project?`. `[SAVED]` reports actual new writes; repeating a note doesn't create a second copy.
