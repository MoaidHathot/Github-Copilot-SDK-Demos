# Exercise 1: List files with a custom tool

**Goal:** Build a Microsoft Copilot SDK app with a tool called `list_files`. Your knowledge base is a folder of files. The tool returns the full path of each file in that folder.

**Example code:** <https://github.com/MoaidHathot/Github-Copilot-SDK-Demos>

## Make a small knowledge base

Create a folder called `kb`. Add these three text files. You will use them in all three exercises.

| File name | Text to put in the file |
| --- | --- |
| `workshop-time.txt` | The workshop starts at 09:30. |
| `workshop-room.txt` | The workshop is in the Cedar Room. |
| `lunch-menu.txt` | Lunch is tomato soup. |

## Build the app

1. Outside the `kb` folder, create a console app and add the SDK:

   ```sh
   dotnet new console -n KnowledgeBase
   cd KnowledgeBase
   dotnet add package Microsoft.Copilot.SDK --version 2.0.4
   ```

2. In `Program.cs`, set `kbFolder` to the **absolute path** of your `kb` folder. This is the full path on your computer, such as `C:\class\kb` or `/home/sam/class/kb`.
3. Write a function called `ListFiles()`. Return `Directory.GetFiles(kbFolder)`. This gives you a list of full paths for the files directly in the folder. You do not need to open the files.
4. Register `ListFiles()` as a custom tool named **`list_files`**. It takes no arguments because the app already knows the folder. Follow the [custom tool example](../../examples/CustomTool.cs) to add your tool to a Copilot session. Use `list_files` in the tool list and the permission handler.
5. Send the session this request: **“Use `list_files` and show me the full path of every file.”** Print the reply.

**Try it:** Run `dotnet run`. You should see three paths. For example, on Windows one might be `C:\class\kb\workshop-room.txt`. Check that each path starts with your own `kb` folder.

Next: [Score the file names](../02-score-file-names/README.md).
