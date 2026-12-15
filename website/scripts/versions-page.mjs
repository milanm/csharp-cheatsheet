// Builds the "C# version history" page from data/csharp-features.json: every feature from
// C# 6 to C# 15 with its before and after code, newest version first, the timeline of
// every C# version since 1.0 (scripts/timeline-data.mjs, styled in src/styles/timeline.css)
// and the "What am I missing?" picker that marks it and filters the feature rows by
// Milan's verdict (scripts/versions-picker.js, inlined).

import GithubSlugger from "github-slugger";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { pagePath } from "./docs-model.mjs";
import { readTimeline } from "./timeline-data.mjs";

// The picker script goes into the page itself, so it runs before the first paint.
const pickerScript = readFileSync(new URL("./versions-picker.js", import.meta.url), "utf8").trim();
// The same file sync-docs.mjs reads; the timeline adds C# 1.0 to 5.0 to it.
const featuresFile = process.env.FEATURES_FILE ?? fileURLToPath(new URL("../../data/csharp-features.json", import.meta.url));

export const versionsSlug = "csharp-versions";
const repoSkills = "https://github.com/milanm/csharp-cheatsheet/tree/main/skills";

// The versions in order. C# 5 is only a starting point for the picker.
const order = ["5", "6", "7", "7.1", "7.2", "7.3", "8", "9", "10", "11", "12", "13", "14", "15"];
const previous = (v) => order[order.indexOf(v) - 1];
const months = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
const monthName = (yyyyMm) => {
  const [y, m] = yyyyMm.split("-").map(Number);
  return `${months[m - 1]} ${y}`;
};
// "Nov 2026", for the timeline.
const shortMonth = (yyyyMm) => {
  const [y, m] = yyyyMm.split("-").map(Number);
  return `${months[m - 1].slice(0, 3)} ${y}`;
};
const escapeHtml = (s) => s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
// Inline Markdown (only `code`) as HTML, for text that goes inside an HTML block.
const inlineHtml = (s) =>
  s
    .split(/(`[^`]*`)/)
    .map((part) => (part.length > 1 && part.startsWith("`") && part.endsWith("`") ? `<code>${escapeHtml(part.slice(1, -1))}</code>` : escapeHtml(part)))
    .join("");
// A code fence longer than any backtick run in the code, so the code can contain ```.
const fence = (code) => "`".repeat(Math.max(3, ...[...code.matchAll(/`+/g)].map((m) => m[0].length + 1)));
// One framework per picker option, the one people search for: .NET Framework for 7.3, .NET Core 3.x for 8.
const frameworkFor = (defaults, v) => defaults.find((d) => d.csharp === v && !/Standard|1\.x|Core 2/.test(d.framework))?.framework;

export function versionsPage(data, sectionTitles, problems) {
  const versions = new Map(data.versions.map((v) => [v.version, v]));
  const features = data.features;
  const defaults = data.defaults ?? [];
  for (const f of features) {
    if (!versions.has(f.version)) problems.push(`data/csharp-features.json: ${f.id} has version ${f.version}, which is not in "versions"`);
    if (f.sheet && !sectionTitles.has(f.sheet)) problems.push(`data/csharp-features.json: ${f.id} points to a missing cheat sheet page: ${f.sheet}`);
  }
  const newestFirst = order.slice(1).reverse().filter((v) => features.some((f) => f.version === v));

  // Anchors as Astro makes them: github-slugger over the page headings, in order.
  const slugger = new GithubSlugger();
  const anchorOf = new Map();
  const versionAnchor = new Map();
  slugger.slug("Which C# version do you use?");
  for (const v of newestFirst) {
    versionAnchor.set(v, slugger.slug(`C# ${v}`));
    for (const f of features.filter((x) => x.version === v)) anchorOf.set(f.id, slugger.slug(f.name));
  }

  const count = features.length;
  const lead = [
    `The important C# features from C# 6 to C# 15, newest first. Each one shows the code you wrote before it and the code you write with it.`,
    `The C# compiler checks every example in CI. The new code must build with its C# version and, where the compiler enforces the version, fail with the version before it.`,
  ].join(" ");

  // The verdict word names the call; the note under it says how. "Recommended" avoids
  // reading "Use. Use ...". The picker's Show list filters the rows by these words.
  const verdictWord = { use: "Recommended", careful: "Use with care", rare: "Rarely needed" };
  const approvedVerdict = (f) =>
    f.verdict?.status === "approved" && f.verdict.note ? (verdictWord[f.verdict.value] ? f.verdict.value : "use") : null;

  // The picker. It is hidden until the script runs, so a reader without JavaScript sees no
  // dead controls; the defaults table and the timeline below work without it.
  const defaultFrom = "12";
  const pickerData = {
    count: features.length,
    order,
    verdicts: verdictWord,
    versions: data.versions.map((v) => ({ version: v.version, anchor: versionAnchor.get(v.version), framework: frameworkFor(defaults, v.version) })),
    features: features.map((f) => ({ id: f.id, name: f.name, version: f.version, anchor: anchorOf.get(f.id), verdict: approvedVerdict(f) })),
  };
  const latest = order[order.length - 1];
  const option = (v, selected) => {
    const framework = frameworkFor(defaults, v);
    const label = `C# ${v}${framework ? ` · ${framework}` : ""}`;
    return `<option value="${v}"${v === selected ? " selected" : ""}>${escapeHtml(label)}</option>`;
  };
  const options = order.map((v) => option(v, defaultFrom)).join("");
  const toOptions = order.slice(1).map((v) => option(v, latest)).join("");
  // Show: all features (the default) or only the ones with one verdict (?show=use).
  const showOptions = [`<option value="all" selected>All features</option>`, ...Object.entries(verdictWord).map(([value, word]) => `<option value="${value}">${escapeHtml(word)}</option>`)].join("");
  const picker = `<div class="cv-picker" id="cv-picker" hidden data-pagefind-ignore>
<p class="cv-intro">Pick your version and the one you want to move to. The timeline marks the versions that are new for you. Show keeps only the features with one rating.</p>
<p class="cv-ask"><span class="cv-field"><label for="cv-from">I use</label> <select id="cv-from">${options}</select></span> <span class="cv-field" id="cv-to-field"><label for="cv-to">Move to</label> <select id="cv-to">${toOptions}</select></span> <span class="cv-field"><label for="cv-show">Show</label> <select id="cv-show">${showOptions}</select></span></p>
</div>`;
  // Above the timeline: what the picker found; under it, the link to share it. Both hidden
  // until the script runs, like the picker.
  const pickerResult = `<p class="cv-result" id="cv-result" aria-live="polite" hidden data-pagefind-ignore></p>`;
  const pickerShare = `<p class="cv-share" id="cv-share" hidden data-pagefind-ignore><button type="button" id="cv-copy">Copy a link to this list</button> <span id="cv-copied" class="sr-only" aria-live="polite"></span></p>`;
  // The data goes before the picker and the script right after the result line, so the
  // picker and the sentence are in place before the first paint. The timeline comes after
  // the script; window.cvMark, called right after it, marks its rows.
  const pickerJson = `<script type="application/json" id="cv-data">${JSON.stringify(pickerData).replace(/</g, "\\u003c")}</script>`;
  const pickerScripts = `<script>
${pickerScript}
</script>`;
  const markOnLoad = `<script>window.cvMark?.();</script>`;

  const defaultsText = defaults.length
    ? `Your project uses the C# version of its target framework, unless the project file sets \`<LangVersion>\`.\n\n| Target framework | Default C# version |\n| --- | --- |\n${defaults.map((d) => `| ${d.framework} | C# ${d.csharp} |`).join("\n")}\n\nSee [C# language versioning](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning#defaults) on Microsoft Learn.`
    : "";
  // Closed by default: most readers know their version.
  const defaultsTable = defaultsText
    ? `<details class="cv-defaults">\n<summary>Not sure which version you use?</summary>\n\n${defaultsText}\n\n</details>`
    : "";

  // The timeline: every C# version since 1.0, newest first, in the look of Milan's C#/.NET
  // timeline graphics. Each row has the month, a dot on a dotted line, the C# chip with up
  // to three main features under it, and the .NET chip. A column of bands on the right
  // shows the runtime; the bands are only a picture (aria-hidden), each row also names its
  // runtime as text. C# 6 to 15 link to their sections; 1.0 to 5.0 are not on the page.
  // Without JavaScript the timeline shows as it is. The picker only marks the rows that are
  // new for you; it never hides one.
  const rows = readTimeline(featuresFile).sort((a, b) => b.released.localeCompare(a.released));
  const runtimeClass = { "CoreCLR": "core", "CLR 4": "clr4", "CLR 2.0": "clr2", "CLR 1.0": "clr1" };
  for (const r of rows) {
    if (!runtimeClass[r.runtime]) problems.push(`scripts/timeline-data.mjs: C# ${r.version} has runtime ${r.runtime}, which has no band color in versions-page.mjs`);
  }
  const featureWord = (n) => `${n} ${n === 1 ? "feature" : "features"}`;
  const timelineRow = (r) => {
    const name = `C# ${r.version}`;
    const anchor = versionAnchor.get(r.version);
    const onPage = Boolean(anchor && r.onPage);
    const chip = onPage ? `<a class="tl-cs" href="#${anchor}">${name}</a>` : `<span class="tl-cs">${name}</span>`;
    const main = r.features.length ? `${r.features.map(escapeHtml).join(", ")}.` : "";
    // The picker writes "+6 features" into tl-n for a version that is new for you.
    const more = onPage ? ` <a class="tl-more" href="#${anchor}"><span class="tl-n">${featureWord(r.onPage)}</span><span class="sr-only"> in ${name}</span></a>` : "";
    const [platform, family] = r.platform;
    const attrs = onPage ? ` data-version="${r.version}" data-count="${r.onPage}"` : "";
    const marker = onPage ? `<span class="tl-new sr-only">New for you: </span>` : "";
    return [
      `<li class="tl-row"${attrs}>${marker}`,
      `<time class="tl-date" datetime="${r.released}">${shortMonth(r.released)}</time><span class="tl-dot" aria-hidden="true"></span>`,
      `<div class="tl-main">${chip}<p class="tl-fs">${main}${more}</p></div>`,
      `<p class="tl-plat"><span class="tl-chip tl-${family}">${escapeHtml(platform)}</span> <span class="tl-rt">${escapeHtml(r.runtime)}</span></p>`,
      `</li>`,
    ].join("");
  };
  // One band per run of rows with the same runtime, placed on those rows of the grid.
  const bands = [];
  rows.forEach((r, i) => {
    const last = bands[bands.length - 1];
    if (last && last.runtime === r.runtime) last.end = i + 2;
    else bands.push({ runtime: r.runtime, start: i + 1, end: i + 2 });
  });
  const band = (b) =>
    `<li class="tl-band tl-rt-${runtimeClass[b.runtime] ?? "core"}" aria-hidden="true" style="grid-row: ${b.start} / ${b.end}"><span>${escapeHtml(b.runtime)}</span></li>`;
  const overview = `<ol class="tl not-content" id="cv-list" aria-label="C# versions, newest first" data-pagefind-ignore>\n${[
    ...rows.map(timelineRow),
    ...bands.map(band),
  ].join("\n")}\n</ol>`;
  const timelineIntro = `Every C# version since ${rows[rows.length - 1].released.slice(0, 4)}, newest first, with the .NET it came with and its main features.`;
  // The same list as plain Markdown, for llms-full.txt.
  const plainOverview = newestFirst
    .map((v) => `- C# ${v}: ${features.filter((f) => f.version === v).map((f) => f.name).join(", ")}`)
    .join("\n");

  const codeBlocks = (f) => [
    ...(f.before ? [`${fence(f.before)}csharp title="Before (C# ${previous(f.version)})"\n${f.before}\n${fence(f.before)}`] : []),
    `${fence(f.after)}csharp title="C# ${f.version}"\n${f.after}\n${fence(f.after)}`,
  ];
  const checkNote = (f) =>
    f.check === "none" ? [`The compiler does not enforce C# ${f.version} for this example, so it also builds with C# ${previous(f.version)}.`] : [];
  const moreLinks = (f) => {
    const links = [];
    if (f.learn) links.push(`[Microsoft Learn](${f.learn})`);
    if (f.sheet) links.push(`[${sectionTitles.get(f.sheet)}](${pagePath(f.sheet)}) in this cheat sheet`);
    return links.length ? [`More: ${links.join(" · ")}`] : [];
  };
  const summaryOf = (f) => (f.needs ? `${f.summary} It needs ${f.needs}.` : f.summary);

  // On the page each feature is one row: name, verdict and one sentence. A click opens
  // Milan's note and the code, so the page reads as a list and not as 66 code samples.
  // The heading keeps its anchor, so links from the list above and from other pages still
  // land on it (the script opens the row).
  const featureRow = (f) => {
    const value = approvedVerdict(f);
    const word = value ? `<strong class="cv-word cv-${value}">${verdictWord[value]}</strong>` : "";
    const head = `<summary><span class="cv-fhead"><h3 id="${anchorOf.get(f.id)}">${escapeHtml(f.name)}</h3> ${word}</span> <span class="cv-fsum">${inlineHtml(f.summary)}</span></summary>`;
    // What the feature needs from the target framework goes inside, to keep the row short.
    const needs = f.needs ? [`<p class="cv-needs">It needs ${inlineHtml(f.needs)}.</p>`] : [];
    const note = value ? [`<p class="cv-note">${inlineHtml(f.verdict.note)}</p>`] : [];
    // data-verdict is what the Show filter matches (versions-picker.js, brand.css).
    const open = `<details class="cv-feature"${value ? ` data-verdict="${value}"` : ""}>`;
    return [`${open}\n${head}`, ...needs, ...note, ...codeBlocks(f), ...checkNote(f), ...moreLinks(f), `</details>`].join("\n\n");
  };
  // The rows of one version in one block, so the lines between them stay right when the
  // Show filter hides some. A version with no feature of a verdict gets one line for it,
  // hidden until that verdict is picked.
  const featureRows = (v) => {
    const inVersion = features.filter((f) => f.version === v);
    const none = Object.keys(verdictWord)
      .filter((value) => !inVersion.some((f) => approvedVerdict(f) === value))
      .map((value) => `<p class="cv-none" data-verdict="${value}" hidden data-pagefind-ignore>No feature in C# ${v} is marked <strong class="cv-word cv-${value}">${verdictWord[value]}</strong>.</p>`);
    return [`<div class="cv-rows">`, ...none, ...inVersion.map(featureRow), `</div>`].join("\n\n");
  };
  // For llms-full.txt: the same content as plain Markdown, everything open.
  const featurePlain = (f) => {
    const value = approvedVerdict(f);
    const verdict = value ? [`**${verdictWord[value]}.** ${f.verdict.note}`] : [];
    return [`### ${f.name}`, summaryOf(f), ...verdict, ...codeBlocks(f), ...checkNote(f), ...moreLinks(f)].join("\n\n");
  };

  const versionSection = (v, rows) => {
    const meta = versions.get(v);
    const intro = meta
      ? `Released in ${monthName(meta.released)} with ${meta.dotnet}.${meta.learn ? ` [What's new in C# ${v}](${meta.learn}) on Microsoft Learn.` : ""}`
      : "";
    return [`## C# ${v}`, intro, rows].filter(Boolean).join("\n\n");
  };
  const versionBlocks = newestFirst.map((v) => versionSection(v, featureRows(v)));
  const plainBlocks = newestFirst.map((v) => versionSection(v, features.filter((f) => f.version === v).map(featurePlain).join("\n\n")));

  // Right after the last row, before the first paint (versions-picker.js): set hidden on the
  // rows the Show filter leaves out, then open the row a shared link points to.
  const openOnLoad = `<script>window.cvFilter?.();window.cvOpen?.(location.hash.slice(1));</script>`;
  // The same data as the skill for coding agents (scripts/gen-agent-rules.mjs), served from /agents/.
  const agents = `The same list is also a [skill for coding agents](/agents/modern-csharp.md) such as Claude Code, GitHub Copilot, Cursor and Codex. With it, the agent finds the C# version and target framework of your project first, then writes the newest code they allow, including C# 14 and C# 15, which most models have not seen. Add [this short block](/agents/agents-snippet.md) to your AGENTS.md too, so the agent reads the skill when it needs it. [How to install it](${repoSkills}).`;
  const body = [lead, agents, `## Which C# version do you use?`, timelineIntro, pickerJson, picker, defaultsTable, pickerResult, pickerScripts, overview, pickerShare, markOnLoad, ...versionBlocks, openOnLoad]
    .filter(Boolean)
    .join("\n\n");
  // llms-full.txt: no picker, the defaults as a plain section, the list as plain Markdown.
  const plainBody = [
    lead,
    agents.replaceAll("](/agents/", "](https://csharpcheatsheet.dev/agents/"),
    defaultsText ? `## Default C# version for each target framework\n\n${defaultsText}` : "",
    `## All versions\n\n${plainOverview}`,
    ...plainBlocks,
  ]
    .filter(Boolean)
    .join("\n\n");

  return { body, plainBody, count, newestFirst };
}
