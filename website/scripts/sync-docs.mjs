// Copies the pages from ../docs into src/content/docs as Starlight pages.
// Run before every build (npm run build does it). The output folder is generated,
// so edit the files in docs/ instead.
//
// What changes on the way:
//   - the first heading becomes the page title (frontmatter)
//   - <div id="..."> markers used by the README are removed
//   - README links such as (#list-patterns-c-11) point to the right page
//   - links to other files in docs/, such as (../11-pattern-matching.md#...), point to their page

import { copyFileSync, mkdirSync, readFileSync, rmSync, statSync, writeFileSync } from "node:fs";
import { execFileSync } from "node:child_process";
import sharp from "sharp";
import GithubSlugger from "github-slugger";
import { join, dirname, posix } from "node:path";
import { fileURLToPath } from "node:url";
import { readSections, readTrack, tracks, topicGroups, anchorMap, pagePath, headings, headingText, repoRoot } from "./docs-model.mjs";
import { readTimeline } from "./timeline-data.mjs";
import { versionMap } from "./version-map.mjs";

const timeline = readTimeline(join(repoRoot, "data", "csharp-features.json"));
import { seo, site, typescriptPairs } from "./seo.mjs";
import { versionsPage, versionsSlug } from "./versions-page.mjs";
import { agentFiles, generatedDate } from "../../scripts/gen-agent-rules.mjs";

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
  // <!-- ts-context ... --> comments give the TypeScript check its context; readers and
  // llms-full.txt don't need them.
  // The reason a block is skipped (nocheck="...") is for the check only too.
  const source = page.source
    .replace(/^<!--\s*ts-context[\s\S]*?-->\r?\n/gm, "")
    .replace(/^(```ts\b[^\n]*?)\s+nocheck="[^"]*"/gm, "$1");
  const lines = source.split("\n").filter((line) => !/^<div id="[^"]+"><\/div>\s*$/.test(line));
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

const shortTitle = (title) => title.replace(/\s*\([^)]*\)$/, "");

// Single code blocks have no title bar: on a C# site "C#" says nothing. The TypeScript
// and C# pairs keep their titles from the docs.

// A version note in parentheses in prose, headings and tables, such as "(C# 12+)" or
// "(.NET 10)", becomes a chip in the era colors of Milan's timeline (teal for C#, lilac
// for .NET). Code blocks and inline code are left alone. The chip keeps the words without
// the parentheses, so heading anchors stay the same ("records-c-9").
function versionChips(body) {
  const chip = (text) =>
    text.replace(/\((C#|\.NET) (\d+(?:\.\d+)?\+?)\)/g, (m, what, v) => `<span class="ver ver-${what === "C#" ? "cs" : "net"}">${what} ${v}</span>`);
  return body
    .split(/(^```[\s\S]*?^```[^\n]*$)/m)
    .map((part, i) => (i % 2 ? part : part.split(/(`[^`\n]*`)/).map((s, j) => (j % 2 ? s : chip(s))).join("")))
    .join("")
    // Outside headings the chip follows the word before it with no space (the CSS gives it
    // a margin), so it never wraps to a line of its own. Headings keep the space: their
    // anchors come from the text.
    .replace(/^(?!#).*$/gm, (line) => line.replaceAll(' <span class="ver ', '<span class="ver ver-glued '));
}

// Home page: the three ways in that are not topics, right under the intro.
function startLinks() {
  const links = [
    [`/${versionsSlug}/`, "Compare C# versions", "What changed from C# 6 to C# 15"],
    ["/typescript/", "Coming from TypeScript?", "TypeScript and C# side by side"],
    ["/one-page/csharp-cheatsheet.pdf", "Download the PDF", "The whole language on one page"],
  ];
  const items = links.map(([href, label, line]) => `<a href="${href}"><strong>${label}</strong><span>${line}</span></a>`);
  return `<nav class="start-links" aria-label="Start here">\n${items.join("\n")}\n</nav>`;
}

// withExtras: the 404 page has no start links, so it lists the TypeScript and versions pages here.
function topicsBlock(withExtras = true) {
  const bySlug = new Map(sections.map((s) => [s.slug, s]));
  const used = new Set(topicGroups.flatMap((g) => g.items.filter((i) => typeof i === "string")));
  const missing = sections.filter((s) => !s.isHome && !used.has(s.slug)).map((s) => s.slug);
  const groups = missing.length ? [...topicGroups, { label: "More", items: missing }] : topicGroups;
  const item = (i) => {
    if (typeof i !== "string") return `- [${i[0]}](${pagePath(i[1])}#${i[2]})`;
    const section = bySlug.get(i);
    if (!section) throw new Error(`Topic list names a missing page: ${i}`);
    return `- [${shortTitle(section.title)}](${pagePath(i)})`;
  };
  const columns = groups.map((g) => `<div>\n\n### ${g.label}\n\n${g.items.map(item).join("\n")}\n\n</div>`).join("\n");
  const extras = withExtras
    ? `\n\nKnow TypeScript? [Compare it with C#](/typescript/), side by side.\n\nOn an older C# version? [See what you are missing](/${versionsSlug}/), from C# 6 to C# 15.`
    : "";
  return `## Topics\n\n<div class="topics">\n${columns}\n</div>${extras}\n`;
}

// The home page hero: the title and Milan's intro on the left, the hand-drawn version
// map (scripts/version-map.mjs) on the right. It replaces the version map table, which
// stays in the README.
function homePage(body) {
  const [introPart, mapPart = ""] = body.split(/^### C# and \.NET version map$/m);
  const paragraphs = introPart.trim().split(/\n\n+/);
  const lead = paragraphs.filter((p) => /^This C# cheat sheet|^This guide covers/.test(p));
  const rest = paragraphs.filter((p) => !lead.includes(p));
  const mapNotes = mapPart.trim().split(/\n\n+/).filter((p) => !p.startsWith("|"));
  const ltsNote = mapNotes.find((p) => p.startsWith("LTS ")) ?? "";
  const hero = [
    `<div class="hero">`,
    `<div class="hero-text">`,
    `<h1 class="hero-title">C# Cheat Sheet</h1>`,
    lead.join("\n\n"),
    `</div>`,
    // The three ways in come right after the intro, so phones show them on the first
    // screen; on wide screens the CSS puts them in a row under the text and the map.
    startLinks(),
    `<figure class="vmap"><a href="/${versionsSlug}/">${versionMap(timeline)}</a><figcaption>${ltsNote}</figcaption></figure>`,
    `</div>`,
  ].join("\n\n");
  return [
    hero,
    topicsBlock(false),
    homeImages.trim(),
    "## About this cheat sheet",
    rest.join("\n\n"),
    mapNotes.filter((p) => p !== ltsNote).join("\n\n"),
  ]
    .filter(Boolean)
    .join("\n\n")
    .concat("\n");
}

// Search title, description, social title and structured data for one page.
function pageMeta(page) {
  const entry = seo[page.slug];
  if (!entry) {
    problems.push(`${page.file}: no title and description in scripts/seo.mjs for "${page.slug}"`);
    return { description: "", head: "" };
  }
  const url = `${site.url}${page.slug ? `${page.slug}/` : ""}`;
  const author = { "@type": "Person", name: site.author.name, url: site.author.url };
  const isPartOf = { "@type": "WebSite", name: site.name, url: site.url };
  const data = [];
  if (page.isHome) {
    data.push({ "@context": "https://schema.org", "@type": "WebSite", name: site.name, url: site.url, inLanguage: "en", author, publisher: author });
    data.push({ "@context": "https://schema.org", "@type": "Person", ...author, jobTitle: "CTO", worksFor: { "@type": "Organization", name: "Trucking Hub", url: "https://www.truckinghub.com/" }, sameAs: site.author.sameAs });
  } else {
    const updated = lastUpdated(page);
    data.push({
      "@context": "https://schema.org",
      "@type": "TechArticle",
      headline: entry.title,
      description: entry.description,
      url,
      inLanguage: "en",
      ...(updated ? { dateModified: updated } : {}),
      author,
      isPartOf,
    });
    if (page.track) {
      const trackIndex = trackPages.find((p) => p.track === page.track && p.slug === page.track);
      const crumbs = [
        { name: site.name, url: site.url },
        { name: trackIndex.title, url: `${site.url}${trackIndex.slug}/` },
        ...(page.slug === page.track ? [] : [{ name: page.title, url }]),
      ];
      data.push({
        "@context": "https://schema.org",
        "@type": "BreadcrumbList",
        itemListElement: crumbs.map((c, i) => ({ "@type": "ListItem", position: i + 1, name: c.name, item: c.url })),
      });
    }
  }
  const tags = [
    `  - tag: title\n    content: ${JSON.stringify(entry.title)}`,
    `  - tag: meta\n    attrs:\n      property: og:title\n      content: ${JSON.stringify(entry.title)}`,
    ...(page.isHome ? [`  - tag: meta\n    attrs:\n      property: og:type\n      content: website`] : []),
    ...data.map((d) => `  - tag: script\n    attrs:\n      type: application/ld+json\n    content: ${JSON.stringify(JSON.stringify(d))}`),
  ];
  return { description: entry.description, head: `head:\n${tags.join("\n")}\n` };
}

// Date of the last commit that changed the page's file in docs/. A shallow clone
// (Netlify can build from one) would give every page the same date, so fetch the
// history first. Without git, pages show no date.
let history = null;
function lastUpdated(page) {
  if (history === null) {
    try {
      const shallow = execFileSync("git", ["-C", repoRoot, "rev-parse", "--is-shallow-repository"], { encoding: "utf8" }).trim();
      if (shallow === "true") execFileSync("git", ["-C", repoRoot, "fetch", "--unshallow", "--quiet"], { stdio: "ignore" });
      history = true;
    } catch {
      history = false;
    }
  }
  if (!history) return null;
  try {
    const date = execFileSync("git", ["-C", repoRoot, "log", "-1", "--format=%cI", "--", page.gitPath ?? `docs/${page.file}`], { encoding: "utf8" }).trim();
    return date || null;
  } catch {
    return null;
  }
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
const previewSize = {};
for (const image of images) {
  const target = join(publicDir, image.from);
  mkdirSync(dirname(target), { recursive: true });
  copyFileSync(join(repoRoot, image.from), target);
  if (image.preview) {
    const info = await sharp(join(repoRoot, image.from)).resize({ width: 1200 }).webp({ quality: 74 }).toFile(join(publicDir, image.preview));
    previewSize[image.preview] = info;
  }
}

// A preview image with its size set, so the page does not jump while it loads.
const preview = (file, alt, full) => {
  const { width, height } = previewSize[file];
  return `<a href="/${full}"><img src="/${file}" alt="${alt}" width="${width}" height="${height}" loading="lazy" decoding="async"></a>`;
};

// The PDF preview shows only the top of the page (its text is too small to read at this
// size), with the download as a button under it.
const pdfKb = Math.round(statSync(join(repoRoot, "one-page", "csharp-cheatsheet.pdf")).size / 1024);
const homeImages = `
<div class="home-media">

<div>

## One-page cheat sheet

The whole language on a single page, for printing or keeping open on a second screen. It covers C# 15 and .NET 11.

<div class="home-preview">${preview("one-page/csharp-cheatsheet-preview.webp", "C# one-page cheat sheet", "one-page/csharp-cheatsheet.png")}</div>

<p class="home-actions"><a class="home-button" href="/one-page/csharp-cheatsheet.pdf">Download the PDF (${pdfKb} KB)</a> <a href="/one-page/csharp-cheatsheet.png">Open full size</a></p>

</div>

<div>

## Mind map

An overview of the C# language features and concepts covered in this cheat sheet.

<div class="home-preview">${preview("csharp-mindmap-preview.webp", "Mind map of modern C# in seven areas, from data types to code organization", "csharp-mindmap.png")}</div>

<p class="home-actions"><a href="/csharp-mindmap.png">Open full size</a></p>

</div>

</div>
`;

// Page bodies for llms-full.txt: the whole cheat sheet as one Markdown file.
const fullText = [];

for (const page of allPages) {
  const editUrl = `${repoUrl}/edit/main/docs/${page.file}`;
  let body = pageBody(page);

  if (page.isHome) {
    const homeMeta = pageMeta(page);
    body = homePage(body);
    writeFileSync(
      join(outDir, "index.md"),
      frontmatter(
        {
          title: "C# Cheat Sheet",
          description: homeMeta.description,
          editUrl,
          tableOfContents: false,
          // No sidebar and a wider page: the hero and the topics need the room.
          template: "splash",
        },
        homeMeta.head,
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
  // A C# page links to the TypeScript page on the same topic.
  const pair = typescriptPairs[page.slug];
  if (pair) {
    const target = trackPages.find((p) => p.slug === pair);
    if (!target) problems.push(`scripts/seo.mjs: typescriptPairs names a missing page: ${pair}`);
    else body = `${body.trimEnd()}\n\nKnow TypeScript? See [${target.title}](${pagePath(target.slug)}), with TypeScript and C# side by side.\n`;
  }
  const meta = pageMeta(page);
  const updated = lastUpdated(page);
  fullText.push({ page, body });
  writeFileSync(
    outFile,
    frontmatter(
      {
        title: page.title,
        description: meta.description,
        editUrl,
        // The track index sits under a group with the same name, so call it Overview.
        // A long title such as "LINQ (Language Integrated Query)" gets a short sidebar label.
        sidebar: isTrackIndex ? { order: page.order, label: "Overview" } : { order: page.order, label: shortTitle(page.title) },
        // Track pages show code side by side, so they use the full width.
        ...(page.track ? { tableOfContents: false } : {}),
      },
      (updated ? `lastUpdated: ${updated}\n` : "") + meta.head,
    ) + versionChips(body),
  );
}

// The C# version history page, generated from data/csharp-features.json.
const featuresFile = process.env.FEATURES_FILE ?? join(repoRoot, "data", "csharp-features.json");
const featureData = JSON.parse(readFileSync(featuresFile, "utf8"));
{
  const sectionTitles = new Map(sections.filter((s) => !s.isHome).map((s) => [s.slug, shortTitle(s.title)]));
  const versions = versionsPage(featureData, sectionTitles, problems);
  const page = { slug: versionsSlug, file: "csharp-versions", title: "C# version history", gitPath: "data/csharp-features.json" };
  const meta = pageMeta(page);
  const updated = lastUpdated(page);
  // llms-full.txt gets the page without the picker and with the list of versions as plain Markdown.
  fullText.push({ page, body: versions.plainBody });
  writeFileSync(
    join(outDir, `${versionsSlug}.md`),
    frontmatter(
      {
        title: page.title,
        description: meta.description,
        editUrl: `${repoUrl}/edit/main/data/csharp-features.json`,
        // Sixty features make the right-hand contents too long, so it lists the versions only.
        tableOfContents: { minHeadingLevel: 2, maxHeadingLevel: 2 },
      },
      (updated ? `lastUpdated: ${updated}\n` : "") + meta.head,
    ) + versions.body + "\n",
  );
}

// The modern-csharp skill for coding agents (skills/modern-csharp, written by scripts/gen-agent-rules.mjs)
// is served as plain Markdown under /agents/, made by the same code with absolute links:
//   /agents/modern-csharp.md                          SKILL.md
//   /agents/modern-csharp/references/csharp-N.md      the reference files
//   /agents/agents-snippet.md                         the block for AGENTS.md
//   /agents/modern-csharp-examples.md                 all before and after code on one page (the old URL)
const agentPages = agentFiles(featureData, { site: true, generated: generatedDate() });
{
  rmSync(join(publicDir, "agents"), { recursive: true, force: true });
  for (const file of agentPages) {
    mkdirSync(dirname(join(publicDir, file.path)), { recursive: true });
    writeFileSync(join(publicDir, file.path), file.content);
  }
}

// Search shortcuts. Pagefind ignores symbols, so a search for "??=" or "=>" finds nothing.
// The "at a glance" tables of the Operators and Pattern matching pages name each symbol and
// link to its section; public/search-shortcuts.js shows those sections first when the
// whole query is one of these symbols.
{
  const symbolOnly = /^[^A-Za-z0-9\s]+$/;
  const shortcuts = {};
  const add = (symbol, readmeAnchor, title, text, from) => {
    const target = anchors.get(readmeAnchor);
    if (!target) return problems.push(`${from}: search shortcut "${symbol}" points to a missing heading #${readmeAnchor}`);
    const href = `${pagePath(target.page)}${target.anchor ? `#${target.anchor}` : ""}`;
    const list = (shortcuts[symbol] ??= []);
    if (!list.some((s) => s.href === href)) list.push({ href, title, text });
  };
  for (const file of ["07-operators.md", "17-pattern-matching.md"]) {
    const page = byFile.get(file);
    if (!page) continue;
    const intro = page.source.split(/^## /m)[0];
    for (const line of intro.split("\n").filter((l) => l.startsWith("| `"))) {
      const cells = line.replace(/\\\|/g, "\u0000").split("|").slice(1, -1).map((c) => c.replace(/\u0000/g, "|").trim());
      const link = cells[1]?.match(/^\[([^\]]+)\]\(#([^)]+)\)$/);
      if (!link) continue;
      const text = (cells[2] ?? "").replace(/`/g, "").replace(/\s*\((?:C#|\.NET) [^)]+\)/g, "");
      for (const [, symbol] of cells[0].matchAll(/`([^`]+)`/g)) {
        if (symbolOnly.test(symbol)) add(symbol, link[2], `${shortTitle(page.title)}: ${link[1]}`, text, file);
      }
    }
  }
  // Symbols that live in prose pages, not in a table.
  add("$", "string-interpolation", "Strings: String interpolation", "$\"Hello, {name}\" puts values into a string", "sync-docs.mjs");
  add("@", "verbatim-and-raw-string-literals", "Strings: Verbatim and raw string literals", "@\"C:\\temp\" keeps backslashes as they are", "sync-docs.mjs");
  add('"""', "verbatim-and-raw-string-literals", "Strings: Verbatim and raw string literals", '"""...""" holds text with quotes and new lines', "sync-docs.mjs");
  const script = `// Generated by website/scripts/sync-docs.mjs. Do not edit.
// Pagefind ignores symbols, so a search for "??=" finds nothing. When the whole query is a
// C# symbol from the cheat sheet, this lists the sections for it above the results.
(() => {
  const shortcuts = ${JSON.stringify(shortcuts)};
  function place(form, box) {
    const drawer = form.querySelector(".pagefind-ui__drawer");
    if (drawer && box.nextElementSibling !== drawer) form.insertBefore(box, drawer);
    else if (!drawer && box.parentElement !== form) form.append(box);
  }
  function show(input) {
    const form = input.closest(".pagefind-ui__form");
    if (!form) return;
    const root = form.closest(".pagefind-ui");
    const hits = shortcuts[input.value.replace(/\\s+/g, "")];
    let box = form.querySelector(".symbol-hits");
    if (!hits) {
      box?.remove();
      root?.classList.remove("has-symbol-hits");
      return;
    }
    if (!box) {
      box = document.createElement("ul");
      box.className = "symbol-hits";
      box.setAttribute("aria-label", "Sections for this symbol");
      new MutationObserver(() => box.isConnected && place(form, box)).observe(form, { childList: true });
    }
    box.replaceChildren(...hits.map((hit) => {
      const item = document.createElement("li");
      const link = document.createElement("a");
      link.href = hit.href;
      const title = document.createElement("strong");
      title.textContent = hit.title;
      const text = document.createElement("span");
      text.textContent = hit.text;
      link.append(title, text);
      item.append(link);
      return item;
    }));
    place(form, box);
    root?.classList.add("has-symbol-hits");
  }
  // Pagefind clears the box (clear button, Escape) without an input event, so check after
  // every input, click and key press inside the search.
  const check = (event) => {
    const input = event.target instanceof Element
      && event.target.closest("#starlight__search")?.querySelector(".pagefind-ui__search-input");
    if (input) setTimeout(() => show(input));
  };
  for (const type of ["input", "click", "keydown"]) document.addEventListener(type, check);
})();
`;
  writeFileSync(join(publicDir, "search-shortcuts.js"), script);
}

// llms.txt (https://llmstxt.org): a short map of the site for AI tools, plus the full
// text in one file. Both are generated, like the pages.
{
  const absolute = (md) => md.replace(/\]\((\/[^)\s]*)\)/g, `](${site.url.replace(/\/$/, "")}$1)`);
  const line = (p) => `- [${p.title}](${site.url}${p.slug}/): ${seo[p.slug]?.description ?? ""}`;
  const llms = [
    `# ${site.name}`,
    `> ${seo[""].description}`,
    `Written by ${site.author.name} (${site.author.url}). The C# examples are compiled on .NET 11 in CI. The full text of every page is in ${site.url}llms-full.txt.`,
    "## C# language",
    sections.filter((p) => !p.isHome).map(line).join("\n"),
    ...tracks.map((t) => [`## ${t.label}`, trackPages.filter((p) => p.track === t.folder).map(line).join("\n")].join("\n\n")),
    "## C# versions",
    `- [C# version history](${site.url}${versionsSlug}/): ${seo[versionsSlug].description}`,
    "## AI coding agents",
    [
      `- [Modern C# skill for coding agents](${site.url}agents/modern-csharp.md): makes a coding agent find the project's C# version and target framework, then write the newest code they allow, with the syntax of the main C# 14 and C# 15 features.`,
      `- [AGENTS.md snippet](${site.url}agents/agents-snippet.md): a short block for AGENTS.md, CLAUDE.md or .github/copilot-instructions.md that sends the agent to the skill before it uses C# 14 or C# 15.`,
      // The skill's reference files, newest version first
      ...agentPages
        .filter((p) => p.path.startsWith("agents/modern-csharp/references/"))
        .map((p) => `- [${p.content.match(/^# (.+)$/m)[1]}](${site.url}${p.path}): the main features with their code before and after`)
        .reverse(),
      `- [All before and after code](${site.url}agents/modern-csharp-examples.md): every feature from C# 6 to C# 15 on one page`,
    ].join("\n"),
    "## Optional",
    `- [One-page cheat sheet (PDF)](${site.url}one-page/csharp-cheatsheet.pdf): the whole language on one page`,
    `- [Source on GitHub](${repoUrl}): the Markdown files this site is built from`,
  ].join("\n\n");
  writeFileSync(join(publicDir, "llms.txt"), llms + "\n");
  const full = [
    `# ${site.name}\n\n> ${seo[""].description}\n\nWritten by ${site.author.name}. Source: ${repoUrl}`,
    ...fullText.map(({ page, body }) =>
      `# ${page.track && page.slug !== page.track ? `${page.title} (C# for TypeScript developers)` : page.title}\n\nURL: ${site.url}${page.slug}/\n\n${absolute(body).replace(/^<\/?div[^>]*>\s*$/gm, "").replace(/\n{3,}/g, "\n\n").trim()}`,
    ),
  ].join("\n\n");
  writeFileSync(join(publicDir, "llms-full.txt"), full + "\n");
}

// The 404 page: no index, and the topic list so a visitor from an old link can go on.
writeFileSync(
  join(outDir, "404.md"),
  frontmatter(
    { title: "Page not found", editUrl: false, tableOfContents: false, pagefind: false },
    'head:\n  - tag: meta\n    attrs:\n      name: robots\n      content: noindex\n',
  ) + `This page does not exist. Search with the bar at the top, or pick a topic below.\n\n${topicsBlock()}`,
);

if (problems.length) {
  console.error(problems.join("\n"));
  process.exit(1);
}
console.log(`Synced ${allPages.length} pages from docs/ to src/content/docs/.`);
