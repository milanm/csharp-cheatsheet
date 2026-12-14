// Builds the "C# version history" page from data/csharp-features.json: every feature from
// C# 6 to C# 15 with its before and after code, newest version first, and the
// "What am I missing?" picker at the top (public/versions.js runs it).

import GithubSlugger from "github-slugger";
import { pagePath } from "./docs-model.mjs";

export const versionsSlug = "csharp-versions";

// The versions in order. C# 5 is only a starting point for the picker.
const order = ["5", "6", "7", "7.1", "7.2", "7.3", "8", "9", "10", "11", "12", "13", "14", "15"];
const previous = (v) => order[order.indexOf(v) - 1];
const monthName = (yyyyMm) => {
  const [y, m] = yyyyMm.split("-").map(Number);
  return `${["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"][m - 1]} ${y}`;
};
const escapeHtml = (s) => s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
// Text for Markdown headings: a generic such as Span<T> must not read as an HTML tag.
const mdText = (s) => s.replace(/</g, "&lt;").replace(/>/g, "&gt;");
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
  if (defaults.length) slugger.slug("Default C# version for each target framework");
  slugger.slug("All versions");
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
  const pickerData = {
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
  const options = order.map((v) => option(v, "7.3")).join("");
  const toOptions = order.slice(1).map((v) => option(v, latest)).join("");
  const picker = `<div class="cv-picker" id="cv-picker" hidden data-pagefind-ignore>
<p class="cv-intro">Pick your version and the one you want to move to. The list shows the features you get.</p>
<p class="cv-ask"><span class="cv-field"><label for="cv-from">I use</label> <select id="cv-from">${options}</select></span> <span class="cv-field" id="cv-to-field"><label for="cv-to">Move to</label> <select id="cv-to">${toOptions}</select></span></p>
<p class="cv-result" id="cv-result" aria-live="polite"></p>
<div class="cv-missing" id="cv-missing"></div>
<p class="cv-share"><button type="button" id="cv-copy">Copy a link to this list</button> <span id="cv-copied" aria-live="polite"></span></p>
</div>
<script type="application/json" id="cv-data">${JSON.stringify(pickerData).replace(/</g, "\\u003c")}</script>
<script src="/versions.js" defer></script>`;

  const defaultsTable = defaults.length
    ? `### Default C# version for each target framework\n\nYour project uses the C# version of its target framework, unless the project file sets \`<LangVersion>\`.\n\n| Target framework | Default C# version |\n| --- | --- |\n${defaults.map((d) => `| ${d.framework} | C# ${d.csharp} |`).join("\n")}\n\nSee [C# language versioning](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-versioning#defaults) on Microsoft Learn.`
    : "";

  // The overview as rows, not a table, so it fits a phone: the version and its date on
  // the left, the feature links on the right.
  const overview = `<div class="cv-overview">\n${newestFirst
    .map((v) => {
      const meta = versions.get(v);
      const links = features
        .filter((f) => f.version === v)
        .map((f) => `<a href="#${anchorOf.get(f.id)}">${escapeHtml(f.name)}</a>`)
        .join(", ");
      const when = meta ? `<span class="cv-meta">${monthName(meta.released)}</span><span class="cv-meta">${escapeHtml(meta.dotnet)}</span>` : "";
      return `<div class="cv-row"><div><a class="cv-version" href="#${versionAnchor.get(v)}">C# ${v}</a>${when}</div><p>${links}</p></div>`;
    })
    .join("\n")}\n</div>`;

  // The pill names the call; the note under it says how. "Recommended" avoids reading "Use. Use ...".
  const verdictWord = { use: "Recommended", careful: "Use with care", rare: "Rarely needed" };
  const featureBlock = (f) => {
    const summary = f.needs ? `${f.summary} It needs ${f.needs}.` : f.summary;
    const parts = [`### ${mdText(f.name)}`, summary];
    if (f.before) parts.push(`${fence(f.before)}csharp title="Before (C# ${previous(f.version)})"\n${f.before}\n${fence(f.before)}`);
    parts.push(`${fence(f.after)}csharp title="C# ${f.version}"\n${f.after}\n${fence(f.after)}`);
    if (f.check === "none") parts.push(`The compiler does not enforce C# ${f.version} for this example, so it also builds with C# ${previous(f.version)}.`);
    // Milan's call for production code, shown only once he has approved it.
    if (f.verdict?.status === "approved" && f.verdict.note) {
      const value = verdictWord[f.verdict.value] ? f.verdict.value : "use";
      parts.push(`<p class="cv-verdict"><span class="cv-pill cv-${value}">${verdictWord[value]}</span> ${inlineHtml(f.verdict.note)}</p>`);
    }
    const links = [];
    if (f.learn) links.push(`[Microsoft Learn](${f.learn})`);
    if (f.sheet) links.push(`[${sectionTitles.get(f.sheet)}](${pagePath(f.sheet)}) in this cheat sheet`);
    if (links.length) parts.push(`More: ${links.join(" · ")}`);
    return parts.join("\n\n");
  };

  const versionBlocks = newestFirst.map((v) => {
    const meta = versions.get(v);
    const intro = meta
      ? `Released in ${monthName(meta.released)} with ${meta.dotnet}.${meta.learn ? ` [What's new in C# ${v}](${meta.learn}) on Microsoft Learn.` : ""}`
      : "";
    return [`## C# ${v}`, intro, ...features.filter((f) => f.version === v).map(featureBlock)].filter(Boolean).join("\n\n");
  });

  const body = [lead, `## Which C# version do you use?`, picker, defaultsTable, `## All versions`, overview, ...versionBlocks]
    .filter(Boolean)
    .join("\n\n");

  return { body, count, newestFirst };
}
