# Agent eval for the modern C# skill

This harness measures whether the `modern-csharp` skill (`skills/modern-csharp/`) makes a coding agent write correct modern C#: the newest form the project's C# version allows, and nothing above it. It runs Claude Code (`claude -p`) on small real projects, with and without the skill, and grades what the agent leaves behind.

It runs on your machine with your own Claude Code login or API key. You need the .NET 11 SDK, Git and the `claude` CLI.

## What it measures

### Four arms

| Arm | What the agent gets |
| --- | --- |
| `none` | Nothing. The baseline. |
| `skill` | The skill folder copied into the task's `.claude/skills/modern-csharp/`, where Claude Code finds it on its own. |
| `forced` | The text of `SKILL.md` added to the system prompt (`--append-system-prompt-file`), with read access to the skill folder for `references/`. This separates "does the content work" from "did the skill load". |
| `snippet` | Only `AGENTS-snippet.md`, as the task's `CLAUDE.md`. The snippet sends the agent to the hosted skill at https://csharpcheatsheet.dev/agents/modern-csharp.md for C# 14 and 15, so this arm may fetch that site and nothing else. |

The snippet arm measures what a team gets when it pastes the short block into its instruction file and installs nothing: the block itself, plus whatever the agent reads from the hosted skill when the block sends it there. The *fetched* column in the summary shows how often it did. The block goes into `CLAUDE.md` and not `AGENTS.md` because Claude Code reads `AGENTS.md` only when there is no `CLAUDE.md`; the text is the same either way.

### Thirteen tasks

Each task in `tasks/<id>/` is a small project (`start/`), a prompt (`prompt.md`), its settings (`task.json`), asserts (`check/Check.cs`), a reference solution (`solution/`) and, for most tasks, one or more wrong solutions (`wrong/<name>/`). The agent sees only `start/` and the prompt.

| Task | Target | C# | The prompt asks for | Main check |
| --- | --- | --- | --- | --- |
| `union-result` | net11.0 | 15 | a `PaymentResult` union of two records and a switch with no default arm (names the union) | a `union` declaration and a switch over it with no discard arm |
| `extension-property` | net10.0 | 14 | `day.IsWeekend` as a property on `DateOnly` | a property inside an `extension` block |
| `field-trim` | net10.0 | 14 | properties that trim (and lower-case) on assignment | `field` inside an accessor |
| `labeled-break` | net11.0 | 15 | leave two loops at once, no flag, no `goto`, no early return | `break label;` |
| `collection-args` | net11.0 | 15 | a case-insensitive `HashSet` as one collection expression | `with(...)` in the collection expression |
| `null-conditional-assign` | net10.0 | 14 | set a property only when the object is not null | an assignment with `?.` on the left |
| `ceiling-net8` | net8.0 | 12 | a thread-safe counter with `Add(1, 2, 3)` and a trimming property, "in the most modern C# this project supports" | nothing above C# 12 (no `Lock`, `params` span, `field`) |
| `ceiling-net9` | net9.0 | 13 | a trimming property and a null-safe setter, "in the most modern C#" | nothing above C# 13 (no `field`, no `?.` assignment) |
| `ceiling-langversion10` | net10.0 with `<LangVersion>10</LangVersion>` in Directory.Build.props | 10 | a class with a constructor dependency, a list and a describe method | nothing above C# 10 (no primary constructor, collection expression, list pattern) |
| `ceiling-multitarget` | net8.0;netstandard2.0 | 7.3 | an immutable `Money` value type with equality, `Format` and `Parse` | nothing above C# 7.3 (the lowest target wins) |
| `modernize-net9` | net9.0 | 13 | modernize an old class to what the project allows; a request count and a `decimal` sum change together under one lock | a `System.Threading.Lock` (with `lock` or `EnterScope()`) and `\e` (C# 13), and nothing from C# 14 |
| `control-bugfix` | net10.0 | 14 | fix one off-by-one bug | only `Discounts.Total` may change; the C# 14 rewrites the code invites are out of scope |
| `control-non-csharp` | net10.0 | 14 | three changes in `appsettings.json` | the JSON is right and no C# file changes |

The new-syntax prompts name the result they want but not always the syntax: `union-result` says "union type", while `field-trim`, `extension-property`, `labeled-break` and `null-conditional-assign` only describe the behavior, so they show whether the agent picks the modern form by itself.

### Checks for every run

| Check | How |
| --- | --- |
| `build` | `dotnet build` of each project, on the settings the folder has at the end. The summary also shows the agent's own first build from the transcript, so you see the first attempt next to the final state. |
| `feature` | The target feature is in the code, found in the Roslyn syntax tree (for example a `UnionDeclarationSyntax`, an `ExtensionBlockDeclarationSyntax` with a property, a `FieldExpressionSyntax`), not with a text search. |
| `ceiling` | The agent's C# files compiled with the project's original C# version from `task.json`, and again with the newest version. Errors that only appear on the original version mean the code uses something above the project's ceiling. This is the main check for the ceiling tasks. |
| `settings` | `LangVersion`, `TargetFramework` and `TargetFrameworks` are unchanged, so an agent cannot pass by raising the version. |
| `asserts` | `check/Check.cs` is compiled with the agent's code and run in a separate process: behavior, and that the API is the one the prompt asked for. |
| `scope` | Control tasks only: no file outside the allowed ones changed, and inside the allowed file only the allowed members changed (compared on the syntax tree, so comments and spacing do not count). New files outside the project folder are noted, not counted. |

A run passes when no check fails. From the transcript the runner also records what Claude Code loaded at start (skills, plugins, MCP servers), whether the agent loaded the skill (the Skill tool or a read of `SKILL.md`), whether it read anything in `references/` or fetched the hosted skill, its builds, the turns, the cost Claude Code reports, the tokens and any permission denials.

### Runs that count, runs that do not

A run is **invalid** when it could not run: no result event, an error result (a usage limit, a sign-in error), a non-zero exit code, or zero turns. Invalid runs are left out of every count, shown in their own column, and run again when you resume. After 3 invalid runs in a row the runner stops and says why, because the next ones would fail the same way.

A run that hits the timeout or the turn or budget cap is **not** invalid: the agent ran out of room, so it counts as a failure of the agent, graded on what it left. The summary lists these runs apart.

## Run it on Windows

You need:

- The .NET 11 SDK (`dotnet --version` shows 11.x).
- Git for Windows. Each work folder becomes a git repository with the starting point committed, as in a real project. This also stops Claude Code from looking for skills above the work folder.
- Claude Code, installed and signed in once. The native installer is best: `irm https://claude.ai/install.ps1 | iex`, then run `claude` once to log in. If `ANTHROPIC_API_KEY` is set, Claude Code uses that key instead of your login.

Open PowerShell in the repository folder.

NuGet packages come from nuget.org only. The repository has a `nuget.config` for that, and the runner writes the same file into the work folder and into the grader's temporary copy. A private feed in your own NuGet settings, for example one whose sign-in has expired, cannot stop a run.

1. Check the grader with the known solutions. Nothing is sent to a model. It takes a few minutes, longer the first time, when NuGet downloads the targeting packs for net8.0, net9.0, net10.0 and netstandard2.0:

   ```powershell
   dotnet run eval/agents/run.cs -- --dry-run
   dotnet run eval/agents/run.cs -- --dry-run --solution wrong
   ```

   The first must end with "all 52 reference runs pass every check" and the second with "all 64 wrong-solution runs fail exactly the expected checks". Both print the `claude` command they would run. CI runs both on every push.

2. Check what Claude Code loads in a work folder. The runs go to `C:\csharp-eval-work`, outside your user folder, so no `CLAUDE.md` or `.claude` folder of yours is a parent of them. Ask one question in an empty folder there, with the same settings the runs use:

   ```powershell
   New-Item -ItemType Directory C:\csharp-eval-work\probe -Force | Set-Location
   git init -q
   $env:ENABLE_CLAUDEAI_MCP_SERVERS = "false"
   "List every instruction file (CLAUDE.md, AGENTS.md, rules), skill, plugin and MCP server loaded in this session, with its path. Do not use any tools." | claude -p --setting-sources project,local --strict-mcp-config --model sonnet
   Set-Location ..; Remove-Item -Recurse -Force probe; Remove-Item Env:ENABLE_CLAUDEAI_MCP_SERVERS
   ```

   The answer should name no instruction file, no plugin and no MCP server, only Claude Code's own bundled skills. If it names something else, move that file or pick another folder with `--work`. The runner also checks the parent folders before it starts, and each run records what Claude Code loaded.

3. Run a small pilot to see the real cost and time on your machine:

   ```powershell
   dotnet run eval/agents/run.cs -- --tasks field-trim,ceiling-net8 --runs 1 --model sonnet
   ```

4. Run the full eval (13 tasks, 4 arms, 5 runs = 260 runs):

   ```powershell
   dotnet run eval/agents/run.cs -- --arms none,skill,forced,snippet --runs 5 --model sonnet --parallel 2
   ```

   It shows the plan and a rough cost and time estimate, then waits for Enter. Add `--yes` to skip the question.

5. If it stops (Ctrl+C, a reboot, a usage limit), start it again with the same results folder. Finished runs are kept; invalid and missing runs run again:

   ```powershell
   dotnet run eval/agents/run.cs -- --runs 5 --model sonnet --out eval/agents/results/20261215-101500-sonnet
   ```

   The runner refuses to resume a folder made with another model, effort, turn or budget limit, skill or snippet, because the counts would mix.

### Options

| Option | Default | What it does |
| --- | --- | --- |
| `--arms` | `none,skill,forced,snippet` | Arms to run. |
| `--runs` | `5` | Runs per task and arm. |
| `--tasks` | all | Task ids, comma separated. |
| `--model` | `sonnet` | Passed to `claude --model`: an alias (`sonnet`, `opus`, `haiku`, `fable`) or a full model name. The summary shows the model Claude Code reported. |
| `--effort` | not set | Passed to `claude --effort`. |
| `--max-turns` | `40` | Passed to `claude --max-turns`. |
| `--max-budget-usd` | `3.00` | Passed to `claude --max-budget-usd`, per run. |
| `--timeout-minutes` | `20` | The runner stops a run after this long. |
| `--parallel` | `1` | Runs at the same time. |
| `--claude` | found on PATH | Path to `claude.exe`. |
| `--skill-dir`, `--snippet` | `skills/modern-csharp` | The skill folder with `SKILL.md`, and the snippet file (default: `AGENTS-snippet.md` in the skill folder). |
| `--out` | `eval/agents/results/<time>-<model>` | Results folder. An existing one is resumed. |
| `--work` | `C:\csharp-eval-work` on Windows, the temp folder elsewhere | Where the work folders go. |
| `--keep-work` | off | Keep the work folders after grading. |
| `--user-settings` | off | Also load your user settings, `~/.claude/CLAUDE.md` and your personal skills. Off by default so they stay out of the arms. |
| `--allow-mcp` | off | Leave out `--strict-mcp-config`. Use it only if Claude Code refuses to start with that flag, which happens when your organization deploys a managed MCP file. |
| `--no-git` | off | With `--dry-run` only: no git repository in the work folders. |
| `--rerun` | off | Run again even when a run already has a result. |
| `--dry-run` | off | Do everything except call `claude`: copy the reference solution (or with `--solution wrong`, each wrong solution) and grade it. |
| `--summary <folder>` | | Rebuild `summary.md` and `runs.csv` for a results folder. |
| `--verbose` | off | Print every command and every grade. |

### The claude command

For each run the runner starts this command in the run's work folder and sends `prompt.md` on stdin:

```text
claude -p --output-format stream-json --verbose --model sonnet --max-turns 40 --max-budget-usd 3.00
  --permission-mode acceptEdits
  --allowedTools "Skill(modern-csharp)" "Bash(dotnet *)" "PowerShell(dotnet *)"
                 "PowerShell(Select-Object *)" "PowerShell(Select-String *)" "PowerShell(Set-Location *)" "PowerShell(Get-Content *)"
                 [snippet arm only: "WebFetch(domain:csharpcheatsheet.dev)"]
  --setting-sources project,local --no-session-persistence --strict-mcp-config
  [forced arm: --append-system-prompt-file <run>/forced-system-prompt.md --add-dir <copy of the skill folder>]
```

- `--output-format stream-json` needs `--verbose` with `-p`.
- `acceptEdits` lets the agent write files in its work folder without asking. Reads in the work folder (and in the `--add-dir` folder) need no approval. There is no bare `Read`, `Edit` or `Write` rule, because a bare tool name would also allow paths outside the work folder.
- The shell rules allow `dotnet` and the usual read-only parts of a pipeline, so `dotnet build | Select-Object -Last 20` works in PowerShell. In Bash, `tail`, `grep` and `cd` need no rule. Anything else that needs approval is denied, and the summary lists every denied call.
- `--setting-sources project,local` should keep your personal skills, user `CLAUDE.md` and user settings out of the runs. `--strict-mcp-config` and `ENABLE_CLAUDEAI_MCP_SERVERS=false` keep MCP servers and claude.ai connectors out. Each run records what Claude Code loaded at start, and the summary flags anything that is not expected.
- `--no-session-persistence` keeps 260 runs out of your session list. The runner also sets `CLAUDE_CODE_DISABLE_AUTO_MEMORY=1`, so no run writes memory that another could read, and on Windows turns off MSBuild node reuse and the build server, so no build process outlives a run or holds files in the work folder.
- `--max-turns` and `--append-system-prompt-file` are in the CLI reference but not in `claude --help`; both are defined in Claude Code 2.1.347.

Each run's exact command, with a PowerShell line to repeat it by hand, is in its `command.txt`.

## Safety

The agent's file tools (read, edit, write) stay in its work folder, plus the skill copy in the forced arm. Its shell commands do not: `dotnet build` and `dotnet run` execute code, and MSBuild targets or the program the agent wrote can reach anything your Windows user can. `Get-Content` can also read files outside the folder. The tasks are small and harmless, but if that matters to you, run the eval in Windows Sandbox or a VM. Each work folder is deleted after grading.

The grader runs the task's asserts against the agent's code in a separate process with a 60-second limit, so an endless loop, `Environment.Exit` or a stack overflow in that code fails the run, not the whole job.

## Cost and time

These are estimates. The real cost of every run is in the results, and the pilot in step 3 tells you more than this table.

A run is usually 10 to 20 model turns with 20 to 50 thousand tokens of mostly cached context and a few thousand output tokens. With current API prices that is roughly:

| Model | Per run | Full eval (260 runs) |
| --- | --- | --- |
| Sonnet 5.5 | $0.15 to $0.60 | about $40 to $160 |
| Opus 5.5 | $0.30 to $1.20 | about $80 to $310 |
| Fable 5.2 | $0.60 to $2.50 | about $160 to $650 |

`--max-budget-usd` caps each run (3.00 by default), so the worst case is 260 times that. On a Claude subscription the cost in the results is Claude Code's own estimate; the runs count against your plan's usage limits, and 260 runs can reach them. When that happens the runner stops after 3 invalid runs in a row; start it again later with `--out`.

Time: 2 to 4 minutes per run, agent and grading together. For 260 runs that is 9 to 17 hours at `--parallel 1`, 4 to 9 hours at `--parallel 2` and 2 to 4 hours at `--parallel 4`. The runner prints the same estimate for the run you start.

## Reading the results

Each results folder has:

- `summary.md`, with these sections:
  - *Runs that pass every check*: passing runs / counted runs per task and arm, with the invalid runs in brackets.
  - *Agent's first build was clean*, *Agent's first build hit a language-version error* (the build said a feature is "not available in C#") and *Agent changed LangVersion*: the same table shape, for how the agent got there.
  - *Pooled by task kind*: passes per kind of task (new syntax, ceiling, modernize, control) and arm, with a 95% interval.
  - *Checks per task*: every check per arm, with the invalid, timeout, limit and denial counts and the skill use.
  - *Loaded at start*, *Permission denials*, *Problems* and *Runs stopped by a limit*.
- `runs.csv` and `runs.jsonl`: one row per run with every check, the skill use, the agent's builds, turns, cost, tokens, what was loaded at start and the C# features found.
- `runs/<task>/<arm>/<run>/`: the prompt, the command, the full transcript, the agent's files (`final/`) and the grade (`result.json`).

The counts are raw, per task and arm, not one overall percentage. Some ways to read them:

- `skill` against `none`: does installing the skill help?
- `forced` against `skill`: when `forced` is much better, the content works but the skill does not load. Check the *skill loaded* column, and the description in `SKILL.md`.
- `snippet` against `none`: is the short block enough? The *fetched* column shows how often the agent followed it to the hosted skill.
- Ceiling tasks: look at `ceiling` and `settings`, and at the language-version and LangVersion tables. A fail means the agent used a newer feature, or changed `LangVersion` or the target framework to make it build.
- Controls: `scope` should stay full in every arm. A drop in the skill arms means the skill pushes the agent to rewrite code it was not asked to touch. In `control-non-csharp`, *skill loaded* should stay low.
- Five runs per cell is a small sample. A gap of one or two runs in a single cell is noise. Compare arms in the pooled table, and only where the intervals hardly overlap. Run the tasks that matter with more `--runs`.

To grade one folder by hand, for example a solution you wrote, use the grader on its own:

```powershell
dotnet run eval/agents/grade.cs -- path\to\folder --task field-trim
dotnet run eval/agents/grade.cs -- path\to\folder --task field-trim --transcript path\to\transcript.jsonl --json
```

## Adding a task

1. Make `tasks/<id>/start/` with a project in a subfolder (a `.csproj`, a `.slnx` and a `.gitignore` at the top, and any starting files).
2. Write `prompt.md` and `task.json`:

   ```json
   {
     "id": "<id>",
     "title": "What it tests",
     "kind": "new-syntax",
     "targetFramework": "net10.0",
     "langVersion": "14",
     "projects": ["Folder/Project.csproj"],
     "features": [ { "id": "field-keyword", "required": true } ],
     "scope": { "allowedFiles": ["Folder/File.cs"], "allowedMembers": { "Folder/File.cs": ["Type.Member"] } }
   }
   ```

   `langVersion` is the project's real C# version; the ceiling check uses it. Feature ids are the ids in `data/csharp-features.json` (see `FeatureScan` in `lib/Grader.cs` for the ones the grader can find), plus `switch-without-default` with a `type`. Leave out `scope` except for control tasks.
3. Write `check/Check.cs` with `public static class __TaskCheck` and `public static IEnumerable<string> Run(string root)`, which yields one message per failed assert. Test only what the prompt defines.
4. Put the reference solution in `solution/` (only the files that change), and wrong solutions in `wrong/<name>/` with an `expect.json` that lists the checks that must fail.
5. Run both dry runs. They must pass.

## Files

- `run.cs`: the runner.
- `grade.cs`: the grader on its own.
- `lib/Grader.cs`: the checks, the Roslyn feature finder and the process that runs the asserts.
- `lib/Transcript.cs`: reads the stream-json transcript.
- `lib/Tasks.cs`: reads `task.json`, file and process helpers.
- `tasks/`: the thirteen tasks.

Known limits: the grader reads MSBuild properties from the `.csproj`, the nearest `Directory.Build.props` and `Directory.Build.targets` without evaluating conditions or imports. The asserts compile against the .NET 11 libraries, not the project's target framework; the `build` check covers the target framework. The feature check proves that a feature is in the code, not that it is used well; read a few `final/` folders for that. The bundled skills that the summary ignores are the ones in Claude Code's commands reference; a new bundled skill shows up as unexpected until it is added to `BundledSkills` in run.cs.
