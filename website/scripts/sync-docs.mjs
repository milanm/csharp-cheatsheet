// Copies the pages from ../docs into src/content/docs as Starlight pages.
// Run before every build (npm run build does it). The output folder is generated,
// so edit the files in docs/ instead.
//
// What changes on the way:
//   - the first heading becomes the page title (frontmatter)
//   - <div id="..."> markers used by the README are removed
//   - README links such as (#list-patterns-c-110) point to the right page
//   - links to other files in docs/, such as (../11-pattern-matching.md#...), point to their page

import { copyFileSync, mkdirSync, rmSync, writeFileSync } from "node:fs";
import sharp from "sharp";
import GithubSlugger from "github-slugger";
import { join, dirname, posix } from "node:path";
import { fileURLToPath } from "node:url";
import { readSections, readTrack, tracks, anchorMap, pagePath, headings, headingText, repoRoot } from "./docs-model.mjs";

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


// The home page leads with what a visitor came for: the topics, the TypeScript guide,
// the one-page sheet and the mind map. The longer introduction and the version map
// follow under "About this cheat sheet".
const topicGroups = [
  { label: "Basics", items: ["strings", "basic-types-and-literals", "statements", "methods-and-functions", "comments"] },
  {
    label: "Types and data",
    items: ["data-types", ["Records", "data-types", "records-c-90"], "classes-and-inheritance", "generics", "collections", ["LINQ", "collections", "linq-language-integrated-query"]],
  },
  {
    label: "Advanced",
    items: ["pattern-matching", "exceptions", "asynchronous-programming", "delegates-and-events", "code-organization", "whats-new-in-c-14-and-c-15"],
  },
];

function topicsBlock() {
  const bySlug = new Map(sections.map((s) => [s.slug, s]));
  const used = new Set(topicGroups.flatMap((g) => g.items.filter((i) => typeof i === "string")));
  const missing = sections.filter((s) => !s.isHome && !used.has(s.slug)).map((s) => s.slug);
  const groups = missing.length ? [...topicGroups, { label: "More", items: missing }] : topicGroups;
  const item = (i) => {
    if (typeof i !== "string") return `- [${i[0]}](${pagePath(i[1])}#${i[2]})`;
    const section = bySlug.get(i);
    if (!section) throw new Error(`Topic list names a missing page: ${i}`);
    return `- [${section.title}](${pagePath(i)})`;
  };
  const columns = groups.map((g) => `<div>\n\n### ${g.label}\n\n${g.items.map(item).join("\n")}\n\n</div>`).join("\n");
  return `## Topics\n\n<div class="topics">\n${columns}\n</div>\n\nKnow TypeScript? [Compare it with C#](/typescript/), side by side.\n`;
}

function homePage(body) {
  const [introPart, mapPart = ""] = body.split(/^### C# and \.NET version map$/m);
  const paragraphs = introPart.trim().split(/\n\n+/);
  const lead = paragraphs.filter((p) => /^This C# cheat sheet|^This guide covers/.test(p));
  const rest = paragraphs.filter((p) => !lead.includes(p));
  return [
    lead.join("\n\n"),
    topicsBlock(),
    homeImages.trim(),
    "## About this cheat sheet",
    rest.join("\n\n"),
    mapPart ? `### C# and .NET version map\n${mapPart}` : "",
  ]
    .filter(Boolean)
    .join("\n\n")
    .concat("\n");
}

const linkList = (pages) => pages.map((p) => `- [${p.title}](${pagePath(p.slug)})`).join("\n");

rmSync(outDir, { recursive: true, force: true });
mkdirSync(outDir, { recursive: true });

// Images that already live in the repo: the one-page sheet (PNG and PDF) and the mind map.
// The full files are copied as they are; the home page shows a smaller WebP preview.
const publicDir = join(siteDir, "public");
const images = [
  { from: "one-page/csharp-cheatsheet.png", preview: "one-page/csharp-cheatsheet-preview.webp" },
  { from: "one-page/csharp-cheatsheet.pdf" },
  { from: "csharp-mindmap.png", preview: "csharp-mindmap-preview.webp" },
];
for (const image of images) {
  const target = join(publicDir, image.from);
  mkdirSync(dirname(target), { recursive: true });
  copyFileSync(join(repoRoot, image.from), target);
  if (image.preview) {
    await sharp(join(repoRoot, image.from)).resize({ width: 1200 }).webp({ quality: 82 }).toFile(join(publicDir, image.preview));
  }
}

const homeImages = `
## One-page cheat sheet

The whole language on a single page, for printing or keeping open on a second screen. It covers C# 14 and .NET 10, the current LTS release. [Download the PDF](/one-page/csharp-cheatsheet.pdf) or click the image for the full-size version.

[![C# one-page cheat sheet](/one-page/csharp-cheatsheet-preview.webp)](/one-page/csharp-cheatsheet.png)

## Mind map

An overview of the C# language features and concepts covered in this cheat sheet.

[![C# mind map](/csharp-mindmap-preview.webp)](/csharp-mindmap.png)
`;

for (const page of allPages) {
  const editUrl = `${repoUrl}/edit/main/docs/${page.file}`;
  let body = pageBody(page);

  if (page.isHome) {
    body = homePage(body);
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
  // Track pages hide the right-hand contents to make room for code side by side,
  // so they get a short list of their sections under the first paragraph.
  if (page.track && !isTrackIndex) {
    const slugger = new GithubSlugger();
    const sectionsOnPage = headings(page.source)
      .slice(1)
      .filter((h) => h.depth === 2)
      .map((h) => `[${headingText(h.text)}](#${slugger.slug(headingText(h.text))})`);
    if (sectionsOnPage.length > 2) {
      body = body.replace(/\n\n/, `\n\nOn this page: ${sectionsOnPage.join(" · ")}\n\n`);
    }
  }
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
