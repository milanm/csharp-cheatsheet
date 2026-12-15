#!/usr/bin/env node
// Type-checks every ```ts block in docs/typescript/ with the TypeScript compiler and
// reports errors with the Markdown file and line, so a broken example fails CI.
//
//   node scripts/check-typescript.mjs       check all blocks
//   node scripts/check-typescript.mjs -v    also list the blocks that passed
//
// The compiler is the typescript package in website/node_modules, so run `npm ci` in
// website/ first. The compiler settings are read from the tsconfig.json block on the
// "Modules and packages" page, so the examples compile with the settings the pages tell
// the reader to use. That block sets no "lib", so TypeScript uses the default lib for
// its target, which includes the DOM.
//
// Each block is checked as it is published, as its own module (the checker puts
// `export {};` above it). Nothing is added on the fly: a name that a block uses but does
// not declare must come from one of these places, or the block fails. The DOM lib also
// has globals with common names, such as `name` and `status`. A block that uses `name`
// without declaring it gets the DOM's `name`, so give it one in a ts-context comment.
//   - scripts/ts-examples.d.ts: shared stand-ins (User, users, fetchUser, ...). A name
//     the block declares itself wins over the stand-in.
//   - a ts-context comment directly above the block, for what only that block needs.
//     The checker puts its lines above the block's code. Readers do not see it.
//       <!-- ts-context: declare const name: string; -->
//     It can span lines. A `/// <reference lib="..." />` line in it adds that lib for
//     this block only, so put it first.
//   - a block whose title is a file name, such as title="math.ts", is saved under that
//     name, so another block on the same page can import it: import { add } from "./math".
//
// A block that shows a compile error on purpose marks the line with a comment that says
// "Error:", at the end of that line or on its own line right above it. The check fails
// if that line compiles, so the comment stays true, and an error on any other line fails
// the block as usual.
//
// Skip a block with nocheck="reason" in its info string, for example a block that
// imports an npm package: ```ts title="TypeScript" nocheck="imports chalk"
// The summary lists every skipped block with its reason.
//
// The width of code lines is checked by scripts/check-examples.cs.

import { mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from "node:fs";
import { createRequire } from "node:module";
import { tmpdir } from "node:os";
import { dirname, join, relative, resolve, sep } from "node:path";
import { spawnSync } from "node:child_process";
import { fileURLToPath } from "node:url";

const verbose = process.argv.includes("-v");
const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const docsDir = join(root, "docs", "typescript");
const standIns = join(root, "scripts", "ts-examples.d.ts");
const repoPath = (path) => relative(root, path).split(sep).join("/");

const problems = [];
const addProblem = (file, line, id, message) => problems.push({ file, line, id, message });

// The value of key="value" (or key=value) in a fence's info string. A bare key gives "".
function attribute(meta, key) {
  const match = meta.match(new RegExp(`(?:^|\\s)${key}(?:=(?:"([^"]*)"|(\\S+)))?(?=\\s|$)`));
  return match ? (match[1] ?? match[2] ?? "") : undefined;
}

// --- Read the blocks -----------------------------------------------------------------

const blocks = [];
const tsconfigBlocks = [];
for (const name of readdirSync(docsDir).filter((n) => n.endsWith(".md")).sort()) {
  const file = repoPath(join(docsDir, name));
  const page = name.replace(/\.md$/, "");
  const lines = readFileSync(join(docsDir, name), "utf8").split(/\r?\n/);
  let context = null;
  for (let i = 0; i < lines.length; i++) {
    const contextStart = lines[i].match(/^<!--\s*ts-context\b:?(.*)$/);
    if (contextStart) {
      const line = i + 1;
      const contextLines = [];
      let rest = contextStart[1];
      for (;;) {
        const end = rest.indexOf("-->");
        contextLines.push(end >= 0 ? rest.slice(0, end) : rest);
        if (end >= 0 || i + 1 >= lines.length) break;
        rest = lines[++i];
      }
      if (!/^```ts\b/.test(lines[i + 1] ?? "")) {
        addProblem(file, line, "CONTEXT", "A ts-context comment must end on the line right above a ```ts block.");
        continue;
      }
      context = { line, lines: contextLines };
      continue;
    }

    const open = lines[i].match(/^```(\w*)(.*)$/);
    if (!open) continue;
    const start = i + 2; // 1-based line of the first code line
    const code = [];
    for (i++; i < lines.length && !lines[i].startsWith("```"); i++) code.push(lines[i]);
    const [, language, meta] = open;
    if (language === "ts") {
      blocks.push({ file, page, start, lines: code, title: attribute(meta, "title"), nocheck: attribute(meta, "nocheck"), context });
    } else if (language === "json" && attribute(meta, "title") === "tsconfig.json") {
      tsconfigBlocks.push({ file, start, lines: code });
    }
    context = null;
  }
}

// --- Compiler settings: the tsconfig.json shown on the pages ---------------------------

if (tsconfigBlocks.length !== 1) {
  console.error(`Expected one json block with title="tsconfig.json" in docs/typescript/, found ${tsconfigBlocks.length}.`);
  process.exit(1);
}
const shown = tsconfigBlocks[0];
let pageOptions;
try {
  pageOptions = JSON.parse(shown.lines.join("\n")).compilerOptions ?? {};
} catch (e) {
  console.error(`${shown.file}:${shown.start}: the tsconfig.json block is not valid JSON: ${e.message}`);
  process.exit(1);
}
const compilerOptions = {
  // The page does not set these. Top-level await needs module esnext, and an import
  // with no file extension (from "./math") needs moduleResolution bundler. A setting
  // on the page wins.
  module: "esnext",
  moduleResolution: "bundler",
  ...pageOptions,
  // Type-check only, with no @types packages from the disk.
  noEmit: true,
  types: [],
};

// --- Find the compiler -----------------------------------------------------------------

const requireFromWebsite = createRequire(join(root, "website", "package.json"));
let tsPackageJson;
try {
  tsPackageJson = requireFromWebsite.resolve("typescript/package.json");
} catch {
  console.error("TypeScript is not installed. Run `npm ci` in website/ first.");
  process.exit(1);
}
// Only the compiler website/package-lock.json pins; NODE_PATH could point at another one.
if (!resolve(tsPackageJson).startsWith(join(root, "website", "node_modules") + sep)) {
  console.error(`Found TypeScript at ${tsPackageJson}, not in website/node_modules. Run \`npm ci\` in website/ first.`);
  process.exit(1);
}
const tsPackage = JSON.parse(readFileSync(tsPackageJson, "utf8"));
const tsc = join(dirname(tsPackageJson), typeof tsPackage.bin === "string" ? tsPackage.bin : tsPackage.bin.tsc);
console.log(`TypeScript ${tsPackage.version}, settings from ${shown.file}:${shown.start}`);

// --- Write every block as a file in a temporary folder ---------------------------------

const work = mkdtempSync(join(tmpdir(), "check-typescript-"));
const byPath = new Map();
const skipped = [];
const groups = new Map(); // extra libs ("" for none) -> files

for (const block of blocks) {
  block.expected = expectedErrorLines(block);
  block.errors = [];
  if (block.nocheck !== undefined) {
    if (!block.nocheck.trim()) {
      addProblem(block.file, block.start - 1, "NOCHECK", 'Say why the block is skipped: nocheck="reason".');
      block.errors.push("nocheck");
    } else {
      skipped.push(block);
    }
    continue;
  }
  const fileName = /^[\w.-]+\.tsx?$/.test(block.title ?? "") ? block.title : `block-${block.start}.ts`;
  const path = join(work, block.page, fileName);
  if (byPath.has(path)) {
    addProblem(block.file, block.start - 1, "TITLE", `Another block on this page is also saved as ${fileName}.`);
    block.errors.push("title");
    continue;
  }
  const contextLines = block.context?.lines ?? [];
  block.offset = contextLines.length + 1;
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, [...contextLines, "export {};", ...block.lines].join("\n") + "\n");
  byPath.set(path, block);

  const libs = contextLines
    .map((l) => l.match(/^\s*\/\/\/\s*<reference\s+lib="([^"]+)"/)?.[1])
    .filter(Boolean)
    .sort()
    .join(",");
  if (!groups.has(libs)) groups.set(libs, []);
  groups.get(libs).push(path);
}

// --- Compile: one program per set of extra libs, because a lib reference changes the
// --- global types for every file in its program -----------------------------------------

const reported = new Set();
let index = 0;
for (const [libs, files] of groups) {
  const config = join(work, `tsconfig-${index++}.json`);
  writeFileSync(config, JSON.stringify({ compilerOptions, files: [standIns, ...files] }, null, 2));
  const run = spawnSync(process.execPath, [tsc, "-p", config, "--pretty", "false"], { cwd: work, encoding: "utf8" });
  if (run.error) stop(`Could not run ${tsc}: ${run.error.message}`);
  const diagnostics = parseDiagnostics(run.stdout + run.stderr);
  if (run.status !== 0 && diagnostics.length === 0) {
    stop(`tsc failed${libs ? ` (extra libs: ${libs})` : ""}:\n${run.stdout}${run.stderr}`);
  }
  for (const d of diagnostics) {
    // A file that another group imports can be compiled twice. Report it once.
    const key = `${d.path}:${d.line}:${d.code}:${d.message}`;
    if (reported.has(key)) continue;
    reported.add(key);
    record(d);
  }
}

// An expected error that did not happen
for (const block of byPath.values()) {
  for (const line of block.expected.filter((l) => !block.matched?.has(l))) {
    addProblem(block.file, line, "EXPECTED", 'The comment says "Error:", but this line compiles. Fix the code or the comment.');
    block.errors.push("expected");
  }
}

rmSync(work, { recursive: true, force: true });

// --- Report ----------------------------------------------------------------------------

for (const block of blocks) {
  if (verbose && block.nocheck === undefined && block.errors.length === 0) {
    console.log(`ok   ${block.file}:${block.start}`);
  }
}
// A problem with no file is a compiler error about the whole program.
problems.sort((a, b) => (a.file ?? "").localeCompare(b.file ?? "") || a.line - b.line);
for (const p of problems) {
  const where = p.file === null ? "tsc" : p.line > 0 ? `${p.file}:${p.line}` : p.file;
  console.log(`${where}: ${p.id} ${p.message}`);
  if (process.env.GITHUB_ACTIONS === "true") {
    const location = p.file === null ? "" : p.line > 0 ? ` file=${p.file},line=${p.line}` : ` file=${p.file}`;
    console.log(`::error${location}::${p.id} ${p.message}`);
  }
}
if (skipped.length) {
  console.log("\nSkipped:");
  for (const block of skipped) console.log(`  ${block.file}:${block.start}: ${block.nocheck}`);
}
const failed = blocks.filter((b) => b.errors.length > 0).length;
const checked = blocks.length - skipped.length;
console.log(`\n${blocks.length} TypeScript blocks: ${checked - failed} compile, ${failed} with errors, ${skipped.length} skipped.`);
const other = problems.length - blocks.reduce((n, b) => n + b.errors.length, 0);
if (other > 0) console.log(`Other problems: ${other}.`);
process.exit(problems.length === 0 ? 0 : 1);

// --- Helpers ---------------------------------------------------------------------------

// Ends the run when the compiler itself fails, after removing the temporary folder.
function stop(message) {
  console.error(message);
  rmSync(work, { recursive: true, force: true });
  process.exit(1);
}

// tsc --pretty false prints "path(line,col): error TS1234: message". A longer message
// continues on the next lines, indented.
function parseDiagnostics(output) {
  const list = [];
  for (const line of output.split(/\r?\n/)) {
    const inFile = line.match(/^(.+?)\((\d+),(\d+)\): error (TS\d+): (.*)$/);
    const global = line.match(/^error (TS\d+): (.*)$/);
    if (inFile) {
      list.push({ path: resolve(work, inFile[1]), line: Number(inFile[2]), code: inFile[4], message: inFile[5] });
    } else if (global) {
      list.push({ path: null, line: 0, code: global[1], message: global[2] });
    } else if (/^\s+\S/.test(line) && list.length) {
      list.at(-1).message += " " + line.trim();
    }
  }
  return list;
}

// Puts one compiler error on the Markdown line it belongs to.
function record(d) {
  const block = d.path && byPath.get(d.path);
  if (!block) {
    // An error in the stand-ins, or one with no file
    addProblem(d.path ? repoPath(d.path) : null, d.line, d.code, d.message);
    return;
  }
  let line;
  let message = d.message;
  if (d.line <= block.offset - 1) {
    line = block.context.line + d.line - 1;
    message = `In the ts-context comment: ${message}`;
  } else if (d.line === block.offset) {
    line = block.start - 1;
  } else {
    line = block.start + d.line - block.offset - 1;
  }
  if (block.expected.includes(line)) {
    (block.matched ??= new Set()).add(line);
    return;
  }
  addProblem(block.file, line, d.code, message);
  block.errors.push(d.code);
}

// Markdown lines where the block expects a compile error: a line whose comment says
// "Error:", or the line below a comment line that says it.
function expectedErrorLines(block) {
  const lines = [];
  block.lines.forEach((text, k) => {
    const comment = lineComment(text);
    if (comment === null || !/\bError:/.test(comment)) return;
    const ownLine = text.trimStart().startsWith("//");
    lines.push(block.start + k + (ownLine ? 1 : 0));
  });
  return lines;
}

// The text after // on a line, ignoring // inside a string, or null.
function lineComment(text) {
  let quote = null;
  for (let k = 0; k < text.length - 1; k++) {
    const ch = text[k];
    if (quote) {
      if (ch === "\\") k++;
      else if (ch === quote) quote = null;
    } else if (ch === '"' || ch === "'" || ch === "`") {
      quote = ch;
    } else if (ch === "/" && text[k + 1] === "/") {
      return text.slice(k + 2);
    }
  }
  return null;
}
