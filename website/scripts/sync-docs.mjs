// Copies the sections from ../docs into src/content/docs as Starlight pages.
// Run before every build (npm run build does it). The output folder is generated,
// so edit the files in docs/ instead.
//
// What changes on the way:
//   - the first heading becomes the page title (frontmatter)
//   - <div id="..."> markers used by the README are removed
//   - README links such as (#list-patterns-c-110) point to the right page

import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import { readSections, anchorMap, pagePath, headings } from "./docs-model.mjs";

const siteDir = join(dirname(fileURLToPath(import.meta.url)), "..");
const outDir = join(siteDir, "src", "content", "docs");
const repoUrl = "https://github.com/milanm/csharp-cheatsheet";

const sections = readSections();
const anchors = anchorMap(sections);
const problems = [];

function rewriteLinks(body, section) {
  return body.replace(/\]\(#([^)\s]+)\)/g, (whole, anchor) => {
    const target = anchors.get(anchor);
    if (!target) {
      problems.push(`${section.file}: no heading for link #${anchor}`);
      return whole;
    }
    if (target.page === section.slug) return `](#${target.anchor || "_top"})`;
    return `](${pagePath(target.page)}${target.anchor ? `#${target.anchor}` : ""})`;
  });
}

function pageBody(section) {
  const lines = section.source.split("\n").filter((line) => !/^<div id="[^"]+"><\/div>\s*$/.test(line));
  const titleIndex = lines.findIndex((line) => /^#{1,6}\s+/.test(line));
  lines.splice(titleIndex, 1);
  while (lines.length && lines[0].trim() === "") lines.shift();
  return rewriteLinks(lines.join("\n"), section);
}

function frontmatter(fields) {
  const yaml = Object.entries(fields)
    .map(([key, value]) =>
      typeof value === "object"
        ? `${key}:\n${Object.entries(value).map(([k, v]) => `  ${k}: ${JSON.stringify(v)}`).join("\n")}`
        : `${key}: ${JSON.stringify(value)}`,
    )
    .join("\n");
  return `---\n${yaml}\n---\n\n`;
}

rmSync(outDir, { recursive: true, force: true });
mkdirSync(outDir, { recursive: true });

for (const section of sections) {
  const editUrl = `${repoUrl}/edit/main/docs/${section.file}`;
  let body = pageBody(section);

  if (section.isHome) {
    const list = sections
      .filter((s) => !s.isHome)
      .map((s) => `- [${s.title}](${pagePath(s.slug)})`)
      .join("\n");
    body = `${body.trimEnd()}\n\n## Sections\n\n${list}\n`;
    writeFileSync(
      join(outDir, "index.md"),
      frontmatter({
        title: "C# Cheat Sheet",
        description:
          "A quick reference for modern C#, through C# 15 and .NET 11. Every example that needs a specific language or runtime version is labeled.",
        editUrl,
        tableOfContents: false,
      }).replace(
        /\n---\n\n$/,
        // The page title equals the site title, so set the browser tab text directly.
        '\nhead:\n  - tag: title\n    content: "C# Cheat Sheet: modern C# through C# 15 and .NET 11"\n---\n\n',
      ) + body,
    );
    continue;
  }

  const firstLines = headings(section.source).slice(1, 4).map((h) => h.text).join(", ");
  writeFileSync(
    join(outDir, `${section.slug}.md`),
    frontmatter({
      title: section.title,
      description: `C# cheat sheet: ${section.title.toLowerCase()}${firstLines ? ` (${firstLines.replace(/`/g, "")})` : ""}.`,
      editUrl,
      sidebar: { order: section.order },
    }) + body,
  );
}

if (problems.length) {
  console.error(problems.join("\n"));
  process.exit(1);
}
console.log(`Synced ${sections.length} pages from docs/ to src/content/docs/.`);
