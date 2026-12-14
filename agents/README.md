# Modern C# rules for AI coding agents

Coding agents often write C# the way most code on the internet is written, which is several versions old. Sometimes they do the opposite and use a feature the project's C# version does not have yet.

[`modern-csharp/SKILL.md`](modern-csharp/SKILL.md) fixes both. It tells the agent to check the project's C# version and target framework first, then use the newest form they allow. It is short, one line per feature, so it fits in an agent's context. The before and after code for each feature is in [`modern-csharp/examples.md`](modern-csharp/examples.md), and every example compiles on its C# version in CI.

Both files are generated from [`data/csharp-features.json`](../data/csharp-features.json), the same data as the [C# version history](https://csharpcheatsheet.dev/csharp-versions/) page. Run `node scripts/gen-agent-rules.mjs` after you change the data.

## How to use it

- **Claude Code**: copy the `modern-csharp` folder into `.claude/skills/` in your repo, or into `~/.claude/skills/` for all your projects.
- **GitHub Copilot**: paste the text of `SKILL.md` (without the part between the `---` lines) into `.github/copilot-instructions.md`, and change its link to examples.md to the hosted copy below.
- **Cursor, Codex and other agents**: add it to your `AGENTS.md`, or link to it from there.

You can also point an agent at the hosted copy: https://csharpcheatsheet.dev/agents/modern-csharp.md (examples: https://csharpcheatsheet.dev/agents/modern-csharp-examples.md).
