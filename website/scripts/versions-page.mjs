// Builds the "C# version history" page from data/csharp-features.json: every feature from
// C# 6 to C# 15 with its before and after code, newest version first, and the
// "What am I missing?" picker at the top (scripts/versions-picker.js, inlined in the page).

import GithubSlugger from "github-slugger";
import { readFileSync } from "node:fs";
import { pagePath } from "./docs-model.mjs";

// The picker script goes into the page itself, so it runs before the first paint.
const pickerScript = readFileSync(new URL("./versions-picker.js", import.meta.url), "utf8").trim();

export const versionsSlug = "csharp-versions";
const repoAgents = "https://github.com/milanm/csharp-cheatsheet/tree/main/agents";

// The versions in order. C# 5 is only a starting point for the picker.
const order = ["5", "6", "7", "7.1", "7.2", "7.3", "8", "9", "10", "11", "12", "13", "14", "15"];
const previous = (v) => order[order.indexOf(v) - 1];
const monthName = (yyyyMm) => {
  const [y, m] = yyyyMm.split("-").map(Number);
  return `${["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"][m - 1]} ${y}`;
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

  // The picker. It is hidden until the script runs, so a reader without JavaScript sees no
  // dead controls; the defaults table and the list of versions below work without it.
  const defaultFrom = "12";
  const pickerData = {
    count: features.length,
    order,
    versions: data.versions.map((v) => ({ version: v.version, anchor: versionAnchor.get(v.version), framework: frameworkFor(defaults, v.version) })),
    features: features.map((f) => ({ id: f.id, name: f.name, version: f.version, anchor: anchorOf.get(f.id) })),
  };
  const latest = order[order.length - 1];
  const option = (v, selected) => {
    const framework = frameworkFor(defaults, v);
    const label = `C# ${v}${framework ? ` · ${framework}` : ""}`;
    return `<option value="${v}"${v === selected ? " selected" : ""}>${escapeHtml(label)}</option>`;
  };
  const options = order.map((v) => option(v, defaultFrom)).join("");
  const toOptions = order.slice(1).map((v) => option(v, latest)).join("");
  const picker = `<div class="cv-picker" id="cv-picker" hidden data-pagefind-ignore>
<p class="cv-intro">Pick your version and the one you want to move to. The list shows the features you get.</p>
<p class="cv-ask"><span class="cv-field"><label for="cv-from">I use</label> <select id="cv-from">${options}</select></span> <span class="cv-field" id="cv-to-field"><label for="cv-to">Move to</label> <select id="cv-to">${toOptions}</select></span></p>
</div>`;
  // Under the list: what the picker found, then the link to share it. Both hidden
  // until the script runs, like the picker.
  const pickerResult = `<p class="cv-result" id="cv-result" aria-live="polite" hidden data-pagefind-ignore></p>`;
  const pickerShare = `<p class="cv-share" id="cv-share" hidden data-pagefind-ignore><button type="button" id="cv-copy">Copy a link to this list</button> <span id="cv-copied" class="sr-only" aria-live="polite"></span></p>`;
  const pickerScripts = `<script type="application/json" id="cv-data">${JSON.stringify(pickerData).replace(/</g, "\\u003c")}</script>
<script>
${pickerScript}
</script>`;

  const defaultsText = defaults.length
    ? `Your project uses the C# version of its target framework, unless the project file sets \`<LangVersion>\`.\n\n| Target framework | Default C# version |\n| --- | --- |\n${defaults.map((d) => `| ${d.framework} | C# ${d.csharp} |`).join("\n")}\n\nSee [C# language versioning](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning#defaults) on Microsoft Learn.`
    : "";
  // Closed by default: most readers know their version.
  const defaultsTable = defaultsText
    ? `<details class="cv-defaults">\n<summary>Not sure which version you use?</summary>\n\n${defaultsText}\n\n</details>`
    : "";

  // The list of versions as rows, not a table, so it fits a phone: the version, its month
  // and its .NET on the left, one feature per line on the right. Within a version the
  // recommended features come first and the rarely needed ones last, in a quieter color.
  // The picker shows only the rows between the two versions it names.
  const verdictOrder = { use: 0, careful: 1, rare: 2 };
  const verdictOf = (f) => (f.verdict?.status === "approved" && verdictOrder[f.verdict.value] !== undefined ? f.verdict.value : "use");
  const overview = `<div class="cv-overview" id="cv-list" data-pagefind-ignore>\n${newestFirst
    .map((v) => {
      const meta = versions.get(v);
      const inVersion = features
        .filter((f) => f.version === v)
        .map((f, i) => ({ f, i }))
        .sort((a, b) => verdictOrder[verdictOf(a.f)] - verdictOrder[verdictOf(b.f)] || a.i - b.i)
        .map(({ f }) => f);
      const links = inVersion
        .map((f) => `<li${verdictOf(f) === "rare" ? ' class="cv-quiet"' : ""}><a href="#${anchorOf.get(f.id)}">${escapeHtml(f.name)}</a></li>`)
        .join("");
      const when = meta ? `<span class="cv-meta">${monthName(meta.released)}</span><span class="cv-meta">${escapeHtml(meta.dotnet)}</span>` : "";
      return `<div class="cv-row" data-version="${v}" data-count="${inVersion.length}"><div><a class="cv-version" href="#${versionAnchor.get(v)}">C# ${v}</a>${when}</div><ul class="cv-features">${links}</ul></div>`;
    })
    .join("\n")}\n</div>`;
  // The same list as plain Markdown, for llms-full.txt.
  const plainOverview = newestFirst
    .map((v) => `- C# ${v}: ${features.filter((f) => f.version === v).map((f) => f.name).join(", ")}`)
    .join("\n");

  // The verdict word names the call; the note under it says how. "Recommended" avoids
  // reading "Use. Use ...".
  const verdictWord = { use: "Recommended", careful: "Use with care", rare: "Rarely needed" };
  const approvedVerdict = (f) =>
    f.verdict?.status === "approved" && f.verdict.note ? (verdictWord[f.verdict.value] ? f.verdict.value : "use") : null;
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
    return [`<details class="cv-feature">\n${head}`, ...needs, ...note, ...codeBlocks(f), ...checkNote(f), ...moreLinks(f), `</details>`].join("\n\n");
  };
  // For llms-full.txt: the same content as plain Markdown, everything open.
  const featurePlain = (f) => {
    const value = approvedVerdict(f);
    const verdict = value ? [`**${verdictWord[value]}.** ${f.verdict.note}`] : [];
    return [`### ${f.name}`, summaryOf(f), ...verdict, ...codeBlocks(f), ...checkNote(f), ...moreLinks(f)].join("\n\n");
  };

  const versionSection = (v, block) => {
    const meta = versions.get(v);
    const intro = meta
      ? `Released in ${monthName(meta.released)} with ${meta.dotnet}.${meta.learn ? ` [What's new in C# ${v}](${meta.learn}) on Microsoft Learn.` : ""}`
      : "";
    return [`## C# ${v}`, intro, ...features.filter((f) => f.version === v).map(block)].filter(Boolean).join("\n\n");
  };
  const versionBlocks = newestFirst.map((v) => versionSection(v, featureRow));
  const plainBlocks = newestFirst.map((v) => versionSection(v, featurePlain));

  // Opens the row a shared link points to before the first paint (versions-picker.js).
  const openOnLoad = `<script>window.cvOpen?.(location.hash.slice(1));</script>`;
  // The same data as rules for coding agents (scripts/gen-agent-rules.mjs), served from /agents/.
  const agents = `The same list is also a rules file for coding agents such as Claude Code, GitHub Copilot and Cursor: [modern-csharp.md](/agents/modern-csharp.md). With it, the agent checks the C# version and target framework of your project first and then writes the newest code they allow. [How to add it to your agent](${repoAgents}).`;
  const body = [lead, agents, `## Which C# version do you use?`, picker, defaultsTable, pickerResult, overview, pickerShare, pickerScripts, ...versionBlocks, openOnLoad]
    .filter(Boolean)
    .join("\n\n");
  // llms-full.txt: no picker, the defaults as a plain section, the list as plain Markdown.
  const plainBody = [
    lead,
    agents.replace("](/agents/", "](https://csharpcheatsheet.dev/agents/"),
    defaultsText ? `## Default C# version for each target framework\n\n${defaultsText}` : "",
    `## All versions\n\n${plainOverview}`,
    ...plainBlocks,
  ]
    .filter(Boolean)
    .join("\n\n");

  return { body, plainBody, count, newestFirst };
}
