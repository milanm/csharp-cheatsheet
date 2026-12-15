// Writes the modern-csharp skill for coding agents from data/csharp-features.json, so a fix in the
// data fixes every file:
//
//   skills/modern-csharp/SKILL.md            how to find the project's C# version, the code of every
//                                            feature of the two newest versions, one line per feature
//                                            of the two versions before them
//   skills/modern-csharp/references/         before and after code for every feature: one file per
//                                            version from C# 12, C# 6 to 7.3 and C# 8 to 11 in one file each
//   skills/modern-csharp/AGENTS-snippet.md   a short block for AGENTS.md, CLAUDE.md or
//                                            .github/copilot-instructions.md
//
// website/scripts/sync-docs.mjs serves the same files under https://csharpcheatsheet.dev/agents/,
// with absolute links, from agentFiles(data, { site: true }).
//
//   node scripts/gen-agent-rules.mjs           write the files
//   node scripts/gen-agent-rules.mjs --check   fail if a file is out of date (CI)
//
// SKILL.md says in metadata.generated when its content last changed. Writing keeps that date when
// nothing else changed, and --check compares with the date that is in the file, so CI does not fail
// on a new day. Raise skillVersion when the layout of the skill changes.

import { readFileSync, writeFileSync, mkdirSync, existsSync, readdirSync, rmSync } from "node:fs";
import { join, dirname, posix, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");
const skillVersion = "2.0";
const siteUrl = "https://csharpcheatsheet.dev/";
const repoUrl = "https://github.com/milanm/csharp-cheatsheet";
const skillDir = "skills/modern-csharp";

const order = ["6", "7", "7.1", "7.2", "7.3", "8", "9", "10", "11", "12", "13", "14", "15"];
// Older versions share a reference file. C# 7.3 is the default for .NET Framework and .NET Standard 2.0,
// so a project on those needs only the first file. Every later version gets its own file, so the file
// names and their URLs stay the same when a new version comes out.
const groups = [
  ["6", "7", "7.1", "7.2", "7.3"],
  ["8", "9", "10", "11"],
];

// Where each file lives in the repo and on the site.
const places = {
  skill: { repo: `${skillDir}/SKILL.md`, site: "agents/modern-csharp.md" },
  snippet: { repo: `${skillDir}/AGENTS-snippet.md`, site: "agents/agents-snippet.md" },
  examples: { repo: null, site: "agents/modern-csharp-examples.md" },
};
const refPlace = (name) => ({ repo: `${skillDir}/references/${name}.md`, site: `agents/modern-csharp/references/${name}.md` });
export const liveSkillUrl = siteUrl + places.skill.site;

const fence = (code) => "`".repeat(Math.max(3, ...[...code.matchAll(/`+/g)].map((m) => m[0].length + 1)));
const csharp = (code) => `${fence(code)}csharp\n${code}\n${fence(code)}`;
// A generic such as Span<T> would read as an HTML tag on GitHub, so escape the brackets.
const md = (s) => s.replace(/</g, "\\<").replace(/>/g, "\\>");
const lowerFirst = (s) => (/^[A-Z][a-z]/.test(s) ? s[0].toLowerCase() + s.slice(1) : s);
const needs = (f) => (f.needs ? ` It needs ${f.needs}.` : "");
const verdictWord = { careful: "Use with care", rare: "Rarely needed" };
const watch = (f) => (f.verdict?.status === "approved" && verdictWord[f.verdict.value] ? ` The cheat sheet rates it "${verdictWord[f.verdict.value]}". ${f.verdict.note}` : "");

export function agentFiles(data, { site = false, generated }) {
  const versions = order.filter((v) => data.features.some((f) => f.version === v));
  const featuresOf = (v) => data.features.filter((f) => f.version === v);
  const previous = (v) => (v === "6" ? "5" : order[order.indexOf(v) - 1]);
  const meta = new Map((data.versions ?? []).map((v) => [v.version, v]));
  const defaults = data.defaults ?? [];
  const defaultFor = (v) => defaults.filter((d) => d.csharp === v).map((d) => d.framework);

  // The two newest versions get their code in SKILL.md, the two before them one line per feature,
  // and older versions only a link to their reference file.
  const inline = versions.slice(-2);
  const brief = versions.slice(-4, -2);
  const older = versions.slice(0, -4);
  const newest = versions.at(-1);
  const newestFramework = defaultFor(newest)[0] ?? `the framework of C# ${newest}`;
  const names = (vs) => vs.map((v) => `C# ${v}`).join(" and ");

  const inGroup = (v) => groups.some((g) => g.includes(v));
  const refs = [
    ...groups.filter((g) => versions.some((v) => g.includes(v))).map((g) => ({ name: `csharp-${g[0]}-to-${g.at(-1)}`, versions: versions.filter((v) => g.includes(v)) })),
    ...versions.filter((v) => !inGroup(v)).map((v) => ({ name: `csharp-${v}`, versions: [v] })),
  ];
  const refOf = (v) => refs.find((r) => r.versions.includes(v));
  const title = (r) => (r.versions.length > 1 ? `C# ${r.versions[0]} to ${r.versions.at(-1)}` : `C# ${r.versions[0]}`);

  // Relative links in the repo, absolute links on the site.
  const link = (from, to) => (site ? siteUrl + to.site : posix.relative(posix.dirname(from.repo), to.repo));

  const shipped = (v) => {
    const m = meta.get(v);
    const frameworks = defaultFor(v);
    if (!m && !frameworks.length) return "";
    const isDefault = frameworks.length ? `the default C# version for ${frameworks.join(", ")}` : "";
    return m ? `C# ${v} shipped with ${m.dotnet}${isDefault ? ` and is ${isDefault}` : ""}.` : `C# ${v} is ${isDefault}.`;
  };

  const featureBlock = (f, level) =>
    [
      `${"#".repeat(level)} ${md(f.name)}`,
      `${f.summary}${needs(f)}${watch(f)}`,
      f.before ? `Before (C# ${previous(f.version)}):\n\n${csharp(f.before)}` : "",
      `With C# ${f.version}:\n\n${csharp(f.after)}`,
      f.check === "none" ? `The compiler does not enforce C# ${f.version} for this example, so it also builds with C# ${previous(f.version)}.` : "",
      f.learn ? `[Microsoft Learn](${f.learn})` : "",
    ]
      .filter(Boolean)
      .join("\n\n");

  const proof = (vs) =>
    vs.length > 1
      ? `Every "With C# N" example compiles with C# N and, where the compiler enforces the version, fails with the version before it.`
      : `Every "With C# ${vs[0]}" example compiles with C# ${vs[0]} and, where the compiler enforces the version, fails with C# ${previous(vs[0])}.`;
  const generatedNote = `Generated from data/csharp-features.json in ${repoUrl}; do not edit by hand.`;

  const refFile = (r) => {
    const place = refPlace(r.name);
    const body =
      r.versions.length > 1
        ? r.versions.map((v) => [`## C# ${v}`, shipped(v), ...featuresOf(v).map((f) => featureBlock(f, 3))].filter(Boolean).join("\n\n")).join("\n\n")
        : [shipped(r.versions[0]), ...featuresOf(r.versions[0]).map((f) => featureBlock(f, 2))].filter(Boolean).join("\n\n");
    return {
      place,
      content: `# ${title(r)}: before and after

The main features of ${title(r)}, each with the code before it and the code with it. ${proof(r.versions)} Part of the [modern-csharp skill](${link(place, places.skill)}). ${generatedNote}

${body}
`,
    };
  };

  // SKILL.md
  const description = [
    `Use for any C# work, such as writing, reviewing, refactoring or fixing C# code, editing .cs or .csproj files, or working in a .NET or ASP.NET Core project, even for a small edit.`,
    `It tells you how to find the project's C# version from LangVersion or the target framework, so you never use a feature above it.`,
    `It shows the syntax of the main ${names(inline)} features (${inline.flatMap(featuresOf).map((f) => lowerFirst(f.name)).join(", ")}).`,
    `${names(inline)} are newer than the training data of most models.`,
  ].join(" ");
  if (description.length > 1024) throw new Error(`The skill description has ${description.length} characters; the limit is 1024.`);
  // A plain YAML scalar ends at ": " or " #".
  if (/: | #/.test(description)) throw new Error(`The skill description cannot hold ": " or " #": ${description}`);

  const defaultsTable = ["| Target framework | In the project file | Default C# version |", "| --- | --- | --- |", ...defaults.map((d) => `| ${d.framework} | ${d.tfm ? d.tfm.replace(/net[a-z]*[0-9.]*[0-9]/g, (t) => `\`${t}\``) : ""} | ${d.csharp} |`)].join("\n");

  const inlineSections = inline
    .map((v) =>
      [
        `## C# ${v}`,
        shipped(v),
        ...featuresOf(v).map((f) => [`### ${md(f.name)}`, `${f.summary}${needs(f)}${watch(f)}`, csharp(f.agent?.code ?? f.after)].join("\n\n")),
      ]
        .filter(Boolean)
        .join("\n\n"),
    )
    .join("\n\n");

  const briefSection = brief.length
    ? [
        `## ${names(brief)}`,
        `This part has one line for each main feature, and the code is in the reference files below.`,
        ...brief.map((v) => [`### C# ${v}`, featuresOf(v).map((f) => `- **${md(f.name)}**: ${f.summary}${needs(f)}${watch(f)}`).join("\n")].join("\n\n")),
      ].join("\n\n")
    : "";

  const refLine = (r, when) => `- [references/${r.name}.md](${link(places.skill, refPlace(r.name))}): ${when}`;
  const refsFor = (vs) => [...new Set([...vs].reverse().map(refOf))];
  const refLines = [
    ...refsFor(inline).map((r) => refLine(r, `read it when you change older code into a ${title(r)} feature and want the code before and after.`)),
    ...refsFor(brief).map((r) => refLine(r, `read it before you write a ${title(r)} feature whose syntax you are not sure of.`)),
    ...refsFor(older).map((r) => {
      const frameworks = r.versions.flatMap(defaultFor);
      return refLine(r, `read it when the project is on ${title(r)}${frameworks.length ? ` (${frameworks.join(", ")})` : ""} and you need to check which forms it allows.`);
    }),
  ].join("\n");
  const olderSection = [
    `## Older versions and the full before and after`,
    older.length ? `Models know C# ${older[0]} to ${older.at(-1)} well, so this file leaves them out. Each reference file has the code before and after each main feature of its version.` : `Each reference file has the code before and after each main feature of its version.`,
    refLines,
  ].join("\n\n");

  const skill = `---
name: modern-csharp
description: ${description}
license: Apache-2.0
metadata:
  author: Milan Milanović
  version: "${skillVersion}"
  generated: "${generated}"
---

# Modern C#

Write C# in the newest form that the project's C# version allows, and never newer. Your training data likely ends before ${names(inline)}, so this file shows the code of the main features they added. It comes from the C# Cheat Sheet by Milan Milanović (${siteUrl}csharp-versions/), and every example compiles on its C# version in CI.

If the project or the installed .NET SDK is newer than C# ${newest} and ${newestFramework}, this copy of the skill is out of date. Tell the developer that a newer version of the skill can be installed.

## Step 1: find the project's C# version

1. Look for \`<LangVersion>\` in the .csproj file, in Directory.Build.props and Directory.Build.targets, and in any .props or .targets file they import.
2. If \`<LangVersion>\` is a number, that is the version. If it is missing, the target framework decides (table below). If it is \`latest\`, \`latestMajor\`, \`default\` or \`preview\`, the compiler uses the newest version it knows, whatever the target framework. In that case, use the version from the table and ask the developer before you use anything newer.
3. Find the target framework in \`<TargetFramework>\`. With \`<TargetFrameworks>\` (several targets), use the lowest C# version of the listed frameworks. A \`<LangVersion>\` inside a condition on the target framework applies only to that target.
4. In a file-based app (one .cs file that runs with \`dotnet run app.cs\`), look for \`#:property LangVersion=...\` and \`#:property TargetFramework=...\` at the top of the file, and for a Directory.Build.props file in its folder or a parent folder. Without them, the app targets the newest .NET of the installed SDK.

A target framework with an operating system part, such as \`net10.0-windows\`, has the same default as \`net10.0\`. A name without a dot, such as \`net48\`, is .NET Framework.

${defaultsTable}

## Step 2: check what the target framework can run

Some features also need types or runtime support that older frameworks do not have. Their entry says "It needs ...". If the project targets an older framework than that, do not use the feature, unless the entry names a package for older targets and the project already has it. Do not add a package on your own. For multi-targeted projects, the oldest target decides.

If \`<LangVersion>\` is higher than the framework's default, the developer chose that version. Use features up to it, except those that need more than the target framework has.

## Step 3: write the code

- Never use a feature newer than the project's C# version. Do not change \`<LangVersion>\` or the target framework on your own. If a newer feature would help, say so and let the developer decide.
- In new code, prefer the newest form that does the same job and that the project's C# version and target framework allow.
- In existing code, follow the style the file already uses, unless you were asked to modernize it. Do not rewrite working code only to use a newer feature.

${[inlineSections, briefSection, olderSection].filter(Boolean).join("\n\n")}
`;

  // AGENTS-snippet.md: short, because the agent reads AGENTS.md on every task.
  const index = inline
    .map((v) => `- C# ${v}: ${featuresOf(v).map((f) => (f.agent?.syntax ? `${lowerFirst(f.name)} (${f.agent.syntax})` : lowerFirst(f.name))).join(", ")}`)
    .join("\n");
  // ".NET Core 3.x and .NET Standard 2.1 are C# 8": the frameworks that share a default, in table order
  const byVersion = [...new Set(defaults.map((d) => d.csharp))].map((v) => {
    const fws = defaultFor(v);
    return `${fws.length > 1 ? `${fws.slice(0, -1).join(", ")} and ${fws.at(-1)} are` : `${fws[0]} is`} C# ${v}`;
  });
  const snippet = `## C# version

Before you write or change C# code, find the project's C# version. It is in \`<LangVersion>\` in the .csproj file, in Directory.Build.props or in a .props file they import. Without it, the target framework decides: ${byVersion.join("; ")}. With several target frameworks, the lowest version wins. If \`<LangVersion>\` is \`latest\`, \`latestMajor\`, \`default\` or \`preview\`, ask before you go above the framework's version. Never write a feature newer than the project's version, and do not change \`<LangVersion>\` yourself.

Your training data likely ends before ${names(inline)}. Before you use one of these features, read the modern-csharp skill or ${liveSkillUrl}:

${index}
`;

  const files = [{ place: places.skill, content: skill }, ...refs.map(refFile), { place: places.snippet, content: snippet }];

  if (site) {
    files.push({
      place: places.examples,
      content: `# Modern C# examples

Before and after code for each feature in the [modern-csharp skill](${link(places.examples, places.skill)}), oldest version first. ${proof(versions)} The same code split by version: ${refs.map((r) => `[${title(r)}](${link(places.examples, refPlace(r.name))})`).join(", ")}. ${generatedNote}

${versions.map((v) => [`## C# ${v}`, shipped(v), ...featuresOf(v).map((f) => featureBlock(f, 3))].filter(Boolean).join("\n\n")).join("\n\n")}
`,
    });
  }

  return files.map((f) => ({ path: site ? f.place.site : f.place.repo, content: f.content }));
}

// The date in the committed SKILL.md, so the site copy and --check use the same one.
export function generatedDate() {
  const file = join(root, places.skill.repo);
  return existsSync(file) ? (readFileSync(file, "utf8").match(/^ {2}generated: "(\d{4}-\d{2}-\d{2})"$/m)?.[1] ?? null) : null;
}

function main() {
  const data = JSON.parse(readFileSync(process.env.FEATURES_FILE ?? join(root, "data", "csharp-features.json"), "utf8"));
  const today = new Date().toISOString().slice(0, 10);
  const read = (path) => (existsSync(join(root, path)) ? readFileSync(join(root, path), "utf8") : null);
  let files = agentFiles(data, { generated: generatedDate() ?? today });
  const stale = files.filter((f) => read(f.path) !== f.content);
  // Reference files that the data no longer produces
  const refDir = join(root, skillDir, "references");
  const wanted = new Set(files.map((f) => f.path));
  const extra = existsSync(refDir) ? readdirSync(refDir).map((n) => `${skillDir}/references/${n}`).filter((p) => !wanted.has(p)) : [];

  if (process.argv.includes("--check")) {
    if (stale.length || extra.length) {
      console.error(`${skillDir} is out of date (${[...stale.map((f) => f.path), ...extra].join(", ")}). Run: node scripts/gen-agent-rules.mjs`);
      process.exit(1);
    }
    console.log(`${skillDir} is up to date.`);
    return;
  }
  // The content changed, so the skill gets today's date.
  if (stale.length) files = agentFiles(data, { generated: today });
  for (const f of files) {
    mkdirSync(dirname(join(root, f.path)), { recursive: true });
    writeFileSync(join(root, f.path), f.content);
  }
  for (const p of extra) rmSync(join(root, p));
  console.log(`Wrote ${files.length} files in ${skillDir} (${data.features.length} features)${stale.length || extra.length ? "" : ", no changes"}.`);
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
