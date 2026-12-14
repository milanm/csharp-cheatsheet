// The "What am I missing?" picker on /csharp-versions/. The page lists every feature;
// this script lists the ones you get when you move from one version to a newer one.
// ?from=12&to=14 in the URL picks the versions, so a list can be shared as a link.
// Without to, the target is the newest version.
(() => {
  const data = JSON.parse(document.getElementById("cv-data").textContent);
  const select = document.getElementById("cv-from");
  const target = document.getElementById("cv-to");
  const targetField = document.getElementById("cv-to-field");
  const result = document.getElementById("cv-result");
  const missing = document.getElementById("cv-missing");
  const copy = document.getElementById("cv-copy");
  const copied = document.getElementById("cv-copied");
  const rank = (v) => data.order.indexOf(v);
  const versionInfo = new Map(data.versions.map((v) => [v.version, v]));
  const latest = data.order[data.order.length - 1];

  const params = new URLSearchParams(location.search);
  const from = params.get("from");
  if (from && rank(from) >= 0) select.value = from;
  const to = params.get("to");
  if (to && rank(to) > rank(select.value)) target.value = to;

  // Only versions newer than the current one can be a target.
  function limitTarget() {
    for (const o of target.options) o.disabled = rank(o.value) <= rank(select.value);
    if (rank(target.value) <= rank(select.value)) target.value = latest;
    targetField.hidden = select.value === latest;
  }
  limitTarget();
  // A version in the URL that was ignored or changed is replaced by what the list shows.
  if (params.has("from") || params.has("to")) history.replaceState(null, "", listUrl());
  // The picker stays hidden in the page until this script runs.
  document.getElementById("cv-picker").hidden = false;

  function show() {
    const mine = select.value;
    const goal = target.value;
    const total = data.features.length;
    if (mine === latest) {
      result.textContent = `You are on the newest version, so all ${total} features on this page are yours.`;
      missing.replaceChildren();
      return;
    }
    const newer = data.features.filter((f) => rank(f.version) > rank(mine) && rank(f.version) <= rank(goal));
    const framework = versionInfo.get(goal)?.framework;
    const runsOn = framework ? ` C#\u00a0${goal} is the default when you target ${framework}.` : "";
    result.textContent =
      goal === latest
        ? `On C#\u00a0${mine}, you miss ${newer.length} of the ${total} features on this page. Moving to C#\u00a0${goal} gives you all of them.${runsOn}`
        : `Moving from C#\u00a0${mine} to C#\u00a0${goal} gives you ${newer.length} of the ${total} features on this page.${runsOn}`;
    const byVersion = new Map();
    for (const f of newer) byVersion.set(f.version, [...(byVersion.get(f.version) ?? []), f]);
    const rows = [...byVersion.keys()]
      .sort((a, b) => rank(b) - rank(a))
      .map((v) => {
        const row = document.createElement("div");
        row.className = "cv-row";
        const head = document.createElement("a");
        head.className = "cv-version";
        head.href = `#${versionInfo.get(v)?.anchor ?? ""}`;
        head.textContent = `C# ${v}`;
        const list = document.createElement("p");
        byVersion.get(v).forEach((f, i) => {
          if (i > 0) list.append(", ");
          const a = document.createElement("a");
          a.href = `#${f.anchor}`;
          a.textContent = f.name;
          list.append(a);
        });
        row.append(head, list);
        return row;
      });
    missing.replaceChildren(...rows);
  }

  // The link keeps to only when it is not the newest version, so old ?from= links still match.
  function listUrl() {
    const url = new URL(location.href);
    url.searchParams.set("from", select.value);
    if (target.value === latest || select.value === latest) url.searchParams.delete("to");
    else url.searchParams.set("to", target.value);
    return url;
  }
  function changed() {
    limitTarget();
    history.replaceState(null, "", listUrl());
    copied.textContent = "";
    show();
  }
  select.addEventListener("change", changed);
  target.addEventListener("change", changed);
  copy.addEventListener("click", async () => {
    const url = listUrl();
    url.hash = "which-c-version-do-you-use";
    try {
      await navigator.clipboard.writeText(url.toString());
      copied.textContent = "Copied.";
    } catch {
      copied.textContent = url.toString();
    }
  });
  show();
})();
