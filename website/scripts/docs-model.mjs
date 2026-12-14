// Reads the cheat sheet sections from ../docs and works out page slugs, titles
// and heading anchors. Used by sync-docs.mjs and astro.config.mjs.

import { readFileSync, readdirSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";
import GithubSlugger from "github-slugger";

export const repoRoot = join(dirname(fileURLToPath(import.meta.url)), "..", "..");
export const docsDir = join(repoRoot, "docs");
export const readmeDir = join(repoRoot, "readme");

const read = (path) => readFileSync(path, "utf8").replace(/\r\n/g, "\n");

/** Plain text of a markdown heading, close to what GitHub and Astro slug. */
export function headingText(markdown) {
  return markdown
    .replace(/<[^>]+>/g, "")
    .replace(/!\[([^\]]*)\]\([^)]*\)/g, "$1")
    .replace(/\[([^\]]*)\]\([^)]*\)/g, "$1")
    .replace(/`([^`]*)`/g, "$1")
    .replace(/(\*\*|__)(.*?)\1/g, "$2")
    .replace(/(\*|_)(.*?)\1/g, "$2");
}

/** Headings outside fenced code blocks, in document order. */
export function headings(markdown) {
  const result = [];
  let fence = null;
  for (const line of markdown.split("\n")) {
    const open = line.match(/^\s*(```+|~~~+)/);
    if (open) {
      if (!fence) fence = open[1][0];
      else if (open[1][0] === fence) fence = null;
      continue;
    }
    if (fence) continue;
    const match = line.match(/^(#{1,6})\s+(.*)$/);
    if (match) result.push({ depth: match[1].length, text: match[2] });
  }
  return result;
}

/** Ids from <div id="..."> markers that the README uses as link targets. */
export function divIds(markdown) {
  return [...markdown.matchAll(/<div id="([^"]+)"><\/div>/g)].map((m) => m[1]);
}

/** All sections in docs/, in order. The 00- file is the home page. */
export function readSections() {
  return readdirSync(docsDir)
    .filter((name) => /^\d{2}-.+\.md$/.test(name))
    .sort()
    .map((file) => {
      const source = read(join(docsDir, file));
      const order = Number(file.slice(0, 2));
      const isHome = order === 0;
      const first = headings(source)[0];
      return {
        file,
        source,
        order,
        isHome,
        slug: isHome ? "" : file.replace(/^\d{2}-/, "").replace(/\.md$/, ""),
        title: headingText(first.text).trim(),
        titleDepth: first.depth,
      };
    });
}

/** The README parts in the order scripts/gen-readme.mjs joins them. */
export function readmeParts(sections) {
  const home = sections.find((s) => s.isHome);
  const rest = sections.filter((s) => !s.isHome);
  return [
    { source: read(join(readmeDir, "header.md")) },
    { source: home.source, section: home },
    { source: read(join(readmeDir, "one-page.md")) },
    { source: read(join(readmeDir, "toc.md")) },
    ...rest.map((section) => ({ source: section.source, section })),
    { source: read(join(readmeDir, "footer.md")) },
  ];
}

/**
 * Maps every anchor that works in the README (GitHub slugs, numbered across the
 * whole file, plus <div id> markers) to the page and the anchor on the website.
 */
export function anchorMap(sections) {
  const map = new Map();
  const readmeSlugger = new GithubSlugger();
  for (const part of readmeParts(sections)) {
    const pageSlugger = new GithubSlugger();
    const section = part.section;
    for (const id of section ? divIds(part.source) : []) {
      map.set(id, { page: section.slug, anchor: "" });
    }
    headings(part.source).forEach((heading, index) => {
      const readmeAnchor = readmeSlugger.slug(headingText(heading.text));
      if (!section) return;
      // The first heading becomes the page title, so it has no anchor on the page.
      if (index === 0) {
        if (!map.has(readmeAnchor)) map.set(readmeAnchor, { page: section.slug, anchor: "" });
        return;
      }
      const pageAnchor = pageSlugger.slug(headingText(heading.text));
      if (!map.has(readmeAnchor)) map.set(readmeAnchor, { page: section.slug, anchor: pageAnchor });
    });
  }
  return map;
}

export const pagePath = (slug) => (slug ? `/${slug}/` : "/");
