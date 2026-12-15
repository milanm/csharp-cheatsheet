# Data

`csharp-features.json` holds the C# features from C# 6 to C# 15, one entry per feature. The versions page on csharpcheatsheet.dev and the skill for coding agents in `skills/modern-csharp/` are generated from it, so a fix here fixes both.

`scripts/check-versions.cs` checks every entry. For a feature of C# N:

- `after` compiles with C# N, and does not compile with the version before it (unless `check` is `none`)
- `before` compiles with the version before N
- `agent.code` compiles with C# N, and not with the version before it (unless `check` is `none`)

Run it with:

```bash
dotnet run scripts/check-versions.cs
```

## Fields

| Field | What it holds |
| --- | --- |
| `id` | Stable kebab-case name. The page anchor comes from `name`, so renaming a feature changes its link |
| `version` | `6`, `7`, `7.1`, `7.2`, `7.3`, `8` ... `15` |
| `name` | Feature name in sentence case |
| `summary` | One or two plain sentences on what the feature lets you do |
| `before` | The same code without the feature. Left out when there was no older way |
| `after` | The code with the feature |
| `agent` | For C# 14 and later: what the skill for coding agents shows. `code` is the short form of `after`, only the lines that show the syntax; it compiles on its own as a program, so it can start with top-level statements. `syntax` is the keyword or syntax that marks the feature, for the index in `AGENTS-snippet.md`. Without `agent`, the skill shows `after`. Run `node scripts/gen-agent-rules.mjs` after a change |
| `output` | `exe` when the code needs a program (top-level statements, `Main`) |
| `check` | `none` for features the compiler does not gate by version; the page then says so under the code |
| `needs` | What the target framework must have, for features that need more than the compiler, such as `.NET 9 or later` |
| `learn` | The Microsoft Learn page for the feature |
| `sheet` | The cheat sheet page that covers the feature, if one does |
| `deck` | `true` when the feature is in Milan's "Modern C# features" deck |
| `verdict` | Milan's call for production code: `use`, `careful` or `rare`, with a short note. Shown on the site only when `status` is `approved`. Run `node scripts/gen-agent-rules.mjs` after a change |

`versions` lists each C# version with its release month, what it shipped with, and its "What's new" page. C# 8 and later shipped with a .NET release; C# 6 to 7.3 shipped with Visual Studio, so `dotnet` names the Visual Studio release for them. `defaults` lists the C# version each target framework uses by default, and `tfm` gives the target framework monikers that a project file uses for it (`net8.0`, `netstandard2.0`).
