# Contributing

Thank you for helping with the C# cheat sheet.

## Where the content lives

The text is in `docs/`, one file per section. The same files build the README and the website, so edit them there and never edit `README.md` by hand.

| Folder | What it holds |
|---|---|
| `docs/` | The cheat sheet sections, in order (`01-comments.md`, `02-strings.md`, ...) |
| `readme/` | Parts that appear only on GitHub: header, one-page sheet, table of contents, footer |
| `scripts/gen-readme.mjs` | Joins `docs/` and `readme/` into `README.md` |
| `scripts/check-examples.cs` | Compiles every C# example in `docs/` |
| `scripts/check-typescript.mjs` | Type-checks every TypeScript example in `docs/typescript/` |
| `website/` | The website (Astro Starlight), built from `docs/` |

## Making a change

1. Edit or add a file in `docs/`. A new section needs a number prefix and a `<div id="...">` line at the top, like the existing files.
2. If you add a section or a heading, add it to `readme/toc.md` too.
3. Run `node scripts/gen-readme.mjs` to rebuild `README.md`.
4. Commit both the `docs/` change and the new `README.md`. CI fails if they don't match.

## Rules for examples

- Label anything that needs a specific version, for example `// C# 15` or `// .NET 11`.
- Mark preview features as *preview*.
- Keep examples short and runnable on the latest .NET release.

## Checking the examples

CI compiles every ```` ```csharp ```` block in `docs/` with the latest C# compiler. Run the same check before you push (it needs the .NET 11 SDK):

```bash
dotnet run scripts/check-examples.cs
```

Errors point to the Markdown file and line. Most examples are fragments, so the check adds what a fragment leaves out:

- Types declared in an earlier block on the same page are available in later blocks.
- Common names such as `Person`, `Order` or `names` come from `scripts/examples/Prelude.cs`. Add a name there when several examples use it.
- Any other unknown name is treated as a variable of type `dynamic`, so a misspelled name is not caught.
- To show code that does not compile on purpose, put `Error:` in a comment on that line.
- To skip a whole block, write ```` ```csharp nocheck ````.

## Checking the TypeScript examples

CI type-checks every ```` ```ts ```` block in `docs/typescript/` with the compiler settings from the `tsconfig.json` on the Modules and packages page. Run it after `npm ci` in `website/`:

```bash
node scripts/check-typescript.mjs
```

- Each block is its own module. Names that many blocks use, such as `User` or `fetchUser`, come from `scripts/ts-examples.d.ts`.
- A block that needs more context gets a `<!-- ts-context: ... -->` comment on the line above the fence. The website and `llms-full.txt` leave it out.
- A block titled with a file name, such as `math.ts`, is saved under that name, so imports between two blocks are checked.
- To show code that does not compile on purpose, put `Error:` in a comment on that line.
- To skip a block, write ```` ```ts nocheck="the reason" ````.

## Running the website locally

```bash
cd website
npm install
npm run dev
```
