// Copies the pages from ../docs into src/content/docs as Starlight pages.
// Run before every build (npm run build does it). The output folder is generated,
// so edit the files in docs/ instead.
//
// What changes on the way:
//   - the first heading becomes the page title (frontmatter)
//   - <div id="..."> markers used by the README are removed
//   - README links such as (#list-patterns-c-110) point to the right page
//   - links to other files in docs/, such as (../11-pattern-matching.md#...), point to their page

import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { join, dirname, posix } from "node:path";
import { fileURLToPath } from "node:url";
import { readSections, readTrack, tracks, anchorMap, pagePath, headings } from "./docs-model.mjs";

const siteDir = join(dirname(fileURLToPath(import.meta.url)), "..");
const outDir = join(siteDir, "src", "content", "docs");
const repoUrl = "https://github.com/milanm/csharp-cheatsheet";

const sections = readSections();
const trackPages = tracks.flatMap((track) => readTrack(track.folder));
const allPages = [...sections, ...trackPages];
const byFile = new Map(allPages.map((page) => [page.file, page]));
const anchors = anchorMap(sections);
const problems = [];

function rewriteLinks(body, page) {
  // README-style links inside the main cheat sheet: (#anchor)
  body = body.replace(/\]\(#([^)\s]+)\)/g, (whole, anchor) => {
    if (page.track) return whole;
    const target = anchors.get(anchor);
    if (!target) {
      problems.push(`${page.file}: no heading for link #${anchor}`);
      return whole;
    }
    if (target.page === page.slug) return `](#${target.anchor || "_top"})`;
    return `](${pagePath(target.page)}${target.anchor ? `#${target.anchor}` : ""})`;
  });

  // Links to other files in docs/: (../11-pattern-matching.md#anchor)
  return body.replace(/\]\(((?!https?:)[^)\s#]+\.md)(#[^)\s]+)?\)/g, (whole, path, hash = "") => {
    const file = posix.normalize(posix.join(posix.dirname(page.file), path));
    const target = byFile.get(file);
    if (!target) {
      problems.push(`${page.file}: link to missing file ${path}`);
      return whole;
    }
    return `](${pagePath(target.slug)}${hash})`;
  });
}

function pageBody(page) {
  const lines = page.source.split("\n").filter((line) => !/^<div id="[^"]+"><\/div>\s*$/.test(line));
  const titleIndex = lines.findIndex((line) => /^#{1,6}\s+/.test(line));
  lines.splice(titleIndex, 1);
  while (lines.length && lines[0].trim() === "") lines.shift();
  return rewriteLinks(lines.join("\n"), page);
}

function frontmatter(fields, extraYaml = "") {
  const yaml = Object.entries(fields)
    .map(([key, value]) =>
      typeof value === "object"
        ? `${key}:\n${Object.entries(value).map(([k, v]) => `  ${k}: ${JSON.stringify(v)}`).join("\n")}`
        : `${key}: ${JSON.stringify(value)}`,
    )
    .join("\n");
  return `---\n${yaml}\n${extraYaml}---\n\n`;
}

const linkList = (pages) => pages.map((p) => `- [${p.title}](${pagePath(p.slug)})`).join("\n");

rmSync(outDir, { recursive: true, force: true });
mkdirSync(outDir, { recursive: true });

for (const page of allPages) {
  const editUrl = `${repoUrl}/edit/main/docs/${page.file}`;
  let body = pageBody(page);

  if (page.isHome) {
    body = `${body.trimEnd()}\n\n## Sections\n\n${linkList(sections.filter((s) => !s.isHome))}\n`;
    for (const track of tracks) {
      body += `\n## ${track.label}\n\n${linkList(trackPages.filter((p) => p.track === track.folder))}\n`;
    }
    writeFileSync(
      join(outDir, "index.md"),
      frontmatter(
        {
          title: "C# Cheat Sheet",
          description:
            "A quick reference for modern C#, through C# 15 and .NET 11. Every example that needs a specific language or runtime version is labeled.",
          editUrl,
          tableOfContents: false,
        },
        // The page title equals the site title, so set the browser tab text directly.
        'head:\n  - tag: title\n    content: "C# Cheat Sheet: modern C# through C# 15 and .NET 11"\n',
      ) + body,
    );
    continue;
  }

  const isTrackIndex = page.track && page.slug === page.track;
  const outFile = join(outDir, isTrackIndex ? `${page.slug}/index.md` : `${page.slug}.md`);
  mkdirSync(dirname(outFile), { recursive: true });
  const subheadings = headings(page.source).slice(1, 4).map((h) => h.text.replace(/`/g, "")).join(", ");
  const description = page.track
    ? `${page.title}: TypeScript and C# side by side.`
    : `C# cheat sheet: ${page.title.toLowerCase()}${subheadings ? ` (${subheadings})` : ""}.`;
  writeFileSync(
    outFile,
    frontmatter({
      title: page.title,
      description,
      editUrl,
      // The track index sits under a group with the same name, so call it Overview.
      sidebar: isTrackIndex ? { order: page.order, label: "Overview" } : { order: page.order },
      // Track pages show code side by side, so they use the full width.
      ...(page.track ? { tableOfContents: false } : {}),
    }) + body,
  );
}

if (problems.length) {
  console.error(problems.join("\n"));
  process.exit(1);
}
console.log(`Synced ${allPages.length} pages from docs/ to src/content/docs/.`);
