# Modern C# skill for coding agents

Coding agents learned C# from code on the internet, and most of that code is several versions old. Their training data also ends before the newest versions came out. So an agent writes C# 10 in a C# 14 project, or it uses a C# 15 feature in a project that is still on C# 12, and the build fails.

The `modern-csharp` skill fixes both. It tells the agent to:

1. Find the project's C# version first, from `<LangVersion>` or the target framework.
2. Never write a feature above that version, and never raise `<LangVersion>` on its own.
3. Use the newest form that the version allows, and follow the style of the file it changes.

The skill shows the code for the main C# 14 and C# 15 features, because most models have never seen them. They include extension members, the `field` keyword, null-conditional assignment, union types, closed hierarchies, labeled `break` and more. Every example compiles on its C# version in CI.

## What is in the folder

| File | What it holds | When the agent reads it |
| --- | --- | --- |
| [`modern-csharp/SKILL.md`](modern-csharp/SKILL.md) | How to find the project's C# version, code for the main C# 14 and C# 15 features, one line for each main C# 12 and C# 13 feature | When it works on C# code |
| [`modern-csharp/references/`](modern-csharp/references/) | The code before and after each main feature from C# 6 to C# 15, in one file per version from C# 12, one for C# 6 to 7.3 and one for C# 8 to 11 | Only the file it needs, when it needs it |
| [`modern-csharp/AGENTS-snippet.md`](modern-csharp/AGENTS-snippet.md) | A short block for your AGENTS.md (see below) | On every task, once you paste it |

`SKILL.md` is about 3,200 tokens, so it costs little when the agent loads it.

## Install

### Any agent, with the skills CLI

```bash
npx skills add milanm/csharp-cheatsheet
```

It asks which agents to install the skill for. It works with Claude Code, GitHub Copilot, Cursor, Codex and many other agents. Add `-g` to install it for all your projects instead of the current one.

### GitHub CLI

```bash
gh skill install milanm/csharp-cheatsheet modern-csharp
```

This needs a GitHub CLI version with the `gh skill` command. Add `--agent claude-code`, or another agent such as `cursor` or `codex`, to pick the agent, and `--scope user` to install it for all your projects.

### Claude Code

Add this repository as a plugin marketplace, then install the plugin:

```text
/plugin marketplace add milanm/csharp-cheatsheet
/plugin install modern-csharp@csharp-cheatsheet
```

On Claude Code 2.1.275 or later, one command does both:

```text
/plugin install modern-csharp --marketplace milanm/csharp-cheatsheet
```

Without the plugin, copy the `modern-csharp` folder into `.claude/skills/` in your repository, or into `~/.claude/skills/` for all your projects.

### GitHub Copilot

Copy the `modern-csharp` folder into `.github/skills/` in your repository, or into `~/.copilot/skills/` for all your projects. Copilot reads skills in the Copilot cloud agent, Copilot CLI, and agent mode in VS Code, Visual Studio and JetBrains IDEs.

### Cursor, Codex and other agents

Use the skills CLI above, or copy the `modern-csharp` folder into `.agents/skills/` in your repository. Cursor, Codex, GitHub Copilot and many other agents read that folder.

### Hosted copy

You can also point an agent at the hosted copy at https://csharpcheatsheet.dev/agents/modern-csharp.md. Its reference files sit next to it, such as https://csharpcheatsheet.dev/agents/modern-csharp/references/csharp-15.md, and all the code is on one page at https://csharpcheatsheet.dev/agents/modern-csharp-examples.md.

## Add the AGENTS.md snippet too

An agent decides on its own when to load a skill, and often it does not. In [Vercel's tests with the Next.js docs](https://vercel.com/blog/agents-md-outperforms-skills-in-our-agent-evals), the agent never called the skill in 56% of the runs, while a short index in AGENTS.md passed every run. In our own test below, Claude Code loaded this skill in every task where the C# version matters, but other agents and setups can behave like Vercel's.

So paste [`AGENTS-snippet.md`](modern-csharp/AGENTS-snippet.md) into your `AGENTS.md`, `CLAUDE.md` or `.github/copilot-instructions.md`. It is about 400 tokens, and the agent reads it on every task. It tells the agent to find the C# version first, lists the C# 14 and C# 15 features with the syntax that marks them, and sends the agent to the skill before it writes one of them. It names the hosted copy too, so it works even where the skill is not installed. The same text is at https://csharpcheatsheet.dev/agents/agents-snippet.md.

## Measured

We tested the skill with the eval in [eval/agents](../eval/agents/README.md) on 15 December 2026. The agent was Claude Code 2.1.345 with Sonnet 5.5. It got 13 small tasks in .NET projects, each 5 times in four setups, so 260 runs in total.

| Setup | Runs that pass every check |
| --- | --- |
| No help | 44 of 65 |
| Skill installed | 65 of 65 |
| Skill text in the system prompt | 65 of 65 |
| Only the AGENTS.md snippet | 65 of 65 |

Without help, the agent never used the `field` keyword, a labeled `break` or null-conditional assignment, which C# 14 and C# 15 added (0 of 5 runs each). In a project that targets net8.0 and netstandard2.0, it raised `LangVersion` in all 5 runs instead of writing C# 7.3 code. In a project with `LangVersion` 10, its first build failed on a newer feature in 3 of 5 runs. With the skill or the snippet, the agent used the new syntax where the project allowed it, kept to the project's C# version, and every first build passed.

The agent loaded the skill by itself in all 55 runs of the 11 tasks where the C# version matters, and in none of the 10 runs of the two control tasks. The snippet was enough for these tasks. In 4 of its 65 runs the agent also read the hosted copy of the skill, as the snippet tells it to. The other 61 runs passed with the snippet only.

These numbers come from one model, our own tasks and 5 runs for each task and setup. A gap of one or two runs means little; a gap of 0 of 5 against 5 of 5 is very unlikely to come from chance. The full report is in [eval/agents/reports/2026-12-15-sonnet-5-5.md](../eval/agents/reports/2026-12-15-sonnet-5-5.md).

## Security

The skill is Markdown only. It has no scripts, hooks or MCP servers, and it asks for no tool permissions. Its links go to csharpcheatsheet.dev, github.com and Microsoft Learn, and it never tells the agent to fetch a page. The AGENTS.md snippet is the one exception: it names the hosted copy, so an agent without the skill can read the syntax there. Read both before you use them, as you would any skill.

## How the files are made

Do not edit the files in `modern-csharp/` by hand. `scripts/gen-agent-rules.mjs` writes them from [`data/csharp-features.json`](../data/csharp-features.json), the same data as the [C# version history](https://csharpcheatsheet.dev/csharp-versions/) page, so a fix in the data fixes the skill, the snippet and the site. The short C# 14 and C# 15 examples in `SKILL.md` come from the `agent` field of each feature.

```bash
node scripts/gen-agent-rules.mjs      # write the files after you change the data
dotnet run scripts/check-versions.cs  # compile every example on its C# version
```

CI runs both and fails when the files do not match the data. The Claude Code plugin catalog is [`.claude-plugin/marketplace.json`](../.claude-plugin/marketplace.json).
