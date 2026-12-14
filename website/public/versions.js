// The "What am I missing?" picker on /csharp-versions/. The page lists every feature;
// this script lists the ones newer than the version you pick. ?from=7.3 in the URL
// picks a version, so a list can be shared as a link.
(() => {
  const data = JSON.parse(document.getElementById("cv-data").textContent);
  const select = document.getElementById("cv-from");
  const result = document.getElementById("cv-result");
  const missing = document.getElementById("cv-missing");
  const copy = document.getElementById("cv-copy");
  const copied = document.getElementById("cv-copied");
  const rank = (v) => data.order.indexOf(v);
  const versionInfo = new Map(data.versions.map((v) => [v.version, v]));

  const from = new URLSearchParams(location.search).get("from");
  if (from && rank(from) >= 0) select.value = from;
  // The picker stays hidden in the page until this script runs.
  document.getElementById("cv-picker").hidden = false;

  function show() {
    const mine = select.value;
    const newer = data.features.filter((f) => rank(f.version) > rank(mine));
    const total = data.features.length;
    if (newer.length === 0) {
      result.textContent = `You are on the newest version, so all ${total} features on this page are yours.`;
      missing.replaceChildren();
      return;
    }
    const latest = data.order[data.order.length - 1];
    result.textContent = `On C# ${mine}, you miss ${newer.length} of the ${total} features on this page. Moving to C# ${latest} gives you all of them.`;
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

  select.addEventListener("change", () => {
    const url = new URL(location.href);
    url.searchParams.set("from", select.value);
    history.replaceState(null, "", url);
    copied.textContent = "";
    show();
  });
  copy.addEventListener("click", async () => {
    const url = new URL(location.href);
    url.searchParams.set("from", select.value);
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
