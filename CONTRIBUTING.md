# Contributing

Thank you for helping with the C# cheat sheet.

## Where the content lives

The text is in `docs/`, one file per section. The same files build the README and the website, so edit them there and never edit `README.md` by hand.

| Folder | What it holds |
|---|---|
| `docs/` | The cheat sheet sections, in order (`01-comments.md`, `02-strings.md`, ...) |
| `readme/` | Parts that appear only on GitHub: header, one-page sheet, table of contents, footer |
| `scripts/gen-readme.mjs` | Joins `docs/` and `readme/` into `README.md` |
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

## Running the website locally

```bash
cd website
npm install
npm run dev
```
