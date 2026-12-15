// The "What am I missing?" picker on /csharp-versions/, inlined into the page right
// after the result line, above the version timeline, so the picker and its sentence are
// in place before the first paint and nothing moves. window.cvMark, called by a one-line
// script right after the timeline, marks its rows and shows the link to share.
// Without JavaScript the picker stays hidden and the timeline shows with no marks.
// The picker never hides a timeline row: it marks the versions after "I use", up to
// "Move to", as new for you (timeline.css draws the mark) and writes "+6 features" in
// their links.
// Show filters the feature rows by Milan's verdict. This script sets data-cv-show on the
// root right away, so brand.css hides the rows that do not match while the page is still
// being read and nothing moves; window.cvFilter, called right after the last row, sets
// hidden on them.
// ?from=12&to=14&show=use in the URL picks the versions and the verdict, so a list can be
// shared as a link. Without to, the target is the newest version; without show, all
// features show.
(() => {
  const data = JSON.parse(document.getElementById("cv-data").textContent);
  const select = document.getElementById("cv-from");
  const target = document.getElementById("cv-to");
  const targetField = document.getElementById("cv-to-field");
  const filter = document.getElementById("cv-show");
  const result = document.getElementById("cv-result");
  const rank = (v) => data.order.indexOf(v);
  const framework = new Map(data.versions.map((v) => [v.version, v.framework]));
  const total = data.count;
  const latest = data.order[data.order.length - 1];
  const nbsp = " ";

  const params = new URLSearchParams(location.search);
  const from = params.get("from");
  if (from && rank(from) >= 0) select.value = from;
  const to = params.get("to");
  if (to && rank(to) > rank(select.value)) target.value = to;
  // Only a value the list offers; anything else keeps "All features".
  const pick = params.get("show");
  if ([...filter.options].some((o) => o.value === pick)) filter.value = pick;

  // The verdict the rows are filtered by, or null for all features.
  const verdict = () => (filter.value === "all" ? null : filter.value);
  const fits = (f) => !verdict() || f.verdict === verdict();

  // Only versions newer than the current one can be a target.
  function limitTarget() {
    for (const o of target.options) o.disabled = rank(o.value) <= rank(select.value);
    if (rank(target.value) <= rank(select.value)) target.value = latest;
    targetField.hidden = select.value === latest;
  }

  // The link keeps to only when it is not the newest version, and show only when it
  // filters, so ?from= links stay short.
  function listUrl() {
    const url = new URL(location.href);
    for (const key of ["from", "to", "show"]) url.searchParams.delete(key);
    url.searchParams.set("from", select.value);
    if (target.value !== latest && select.value !== latest) url.searchParams.set("to", target.value);
    if (verdict()) url.searchParams.set("show", verdict());
    return url;
  }

  // A version is new for you when it comes after "I use", up to "Move to".
  const isNew = (v) => select.value !== latest && rank(v) > rank(select.value) && rank(v) <= rank(target.value);

  // The timeline rows of C# 6 to 15 carry a count; C# 1.0 to 5.0 are older than any
  // version you can pick. With a filter, the count is the features with that verdict.
  // Before the timeline is parsed there are no rows yet.
  function mark() {
    const list = document.getElementById("cv-list");
    if (!list) return;
    for (const row of list.querySelectorAll(".tl-row[data-count]")) {
      const v = row.dataset.version;
      const n = verdict() ? data.features.filter((f) => f.version === v && fits(f)).length : Number(row.dataset.count);
      const on = isNew(v);
      row.classList.toggle("is-new", on);
      // With a filter, the count names the verdict: "+2 Rarely needed", "0 Recommended".
      const word = verdict() ? data.verdicts[verdict()] : n === 1 ? "feature" : "features";
      row.querySelector(".tl-n").textContent = `${on && n ? "+" : ""}${n} ${word}`;
    }
  }

  // The root attribute hides the rows that do not match as soon as they are parsed
  // (brand.css); hidden on each row says the same once the rows are there. A version
  // with no row left shows its one line instead.
  function filterRows() {
    const v = verdict();
    if (v) document.documentElement.dataset.cvShow = v;
    else delete document.documentElement.dataset.cvShow;
    for (const row of document.querySelectorAll("details.cv-feature")) row.hidden = Boolean(v) && row.dataset.verdict !== v;
    for (const line of document.querySelectorAll(".cv-none")) line.hidden = line.dataset.verdict !== v;
  }

  // " 5 of them are marked Recommended.", for the features the sentence counts; nothing
  // without a filter.
  function marked(list) {
    const v = verdict();
    if (!v || !list.length) return "";
    const word = data.verdicts[v];
    const n = list.filter((f) => f.verdict === v).length;
    if (list.length === 1) return n ? ` It is marked ${word}.` : ` It is not marked ${word}.`;
    if (n === list.length) return ` All of them are marked ${word}.`;
    if (n === 0) return ` None of them are marked ${word}.`;
    return ` ${n} of them ${n === 1 ? "is" : "are"} marked ${word}.`;
  }

  function show() {
    const mine = select.value;
    const goal = target.value;
    mark();
    if (mine === latest) {
      result.textContent = `You are on the newest version, so all ${total} features on this page are yours.${marked(data.features)}`;
      return;
    }
    const missed = data.features.filter((f) => isNew(f.version));
    const count = missed.length;
    const fw = framework.get(goal);
    const runsOn = fw ? ` C#${nbsp}${goal} is the default when you target ${fw}.` : "";
    // With a filter, the verdict count takes the place of "gives you all of them".
    const toLatest = verdict() ? marked(missed) : ` Moving to C#${nbsp}${goal} gives you all of them.`;
    result.textContent =
      goal === latest
        ? `On C#${nbsp}${mine}, you miss ${count} of the ${total} features on this page.${toLatest}${runsOn}`
        : `Moving from C#${nbsp}${mine} to C#${nbsp}${goal} gives you ${count} of the ${total} features on this page.${marked(missed)}${runsOn}`;
  }

  function changed() {
    limitTarget();
    history.replaceState(null, "", listUrl());
    filterRows();
    show();
  }

  limitTarget();
  // A choice in the URL that was ignored or changed is replaced by what the picker shows.
  if (params.has("from") || params.has("to") || params.has("show")) history.replaceState(null, "", listUrl());
  filterRows();
  show();
  for (const id of ["cv-picker", "cv-result"]) document.getElementById(id).hidden = false;
  // Right after the timeline and the link to share: mark the rows, show the link.
  window.cvMark = () => {
    mark();
    const share = document.getElementById("cv-share");
    if (share) share.hidden = false;
  };
  // Right after the last feature row.
  window.cvFilter = filterRows;

  // A link to a feature (from another page or a shared URL) opens its row. A row the
  // filter hides brings back all features first, so the link still lands on it.
  // The heading sits in the row's summary, which is always visible, so the browser's own
  // scroll to the anchor lands on it; scrolling here would break the back button.
  function openTarget(id) {
    if (!id) return;
    let heading;
    try {
      heading = document.getElementById(decodeURIComponent(id));
    } catch {
      return;
    }
    const row = heading?.closest("details.cv-feature");
    if (!row) return;
    if (verdict() && row.dataset.verdict !== verdict()) {
      filter.value = "all";
      changed();
    }
    if (!row.open) row.open = true;
  }
  // The page opens the row for a hash on load with this, right after the last row,
  // before the first paint, so nothing moves.
  window.cvOpen = openTarget;
  document.addEventListener("click", (e) => {
    const link = e.target.closest?.('a[href^="#"]');
    if (link) openTarget(link.getAttribute("href").slice(1));
  });
  // Back and forward can land on an entry with another filter in its URL: the control
  // follows the URL before the row opens. Chromium fires only popstate when the query
  // changes too, so both events run this.
  function followUrl() {
    const wanted = new URLSearchParams(location.search).get("show");
    filter.value = [...filter.options].some((o) => o.value === wanted) ? wanted : "all";
    filterRows();
    show();
    openTarget(location.hash.slice(1));
  }
  addEventListener("hashchange", followUrl);
  addEventListener("popstate", followUrl);

  for (const control of [select, target, filter]) control.addEventListener("change", changed);

  // The button sits under the timeline, so it is found when it is clicked.
  let timer;
  document.addEventListener("click", async (e) => {
    const copy = e.target.closest?.("#cv-copy");
    if (!copy) return;
    const status = document.getElementById("cv-copied");
    const url = listUrl();
    url.hash = "which-c-version-do-you-use";
    try {
      await navigator.clipboard.writeText(url.toString());
      copy.textContent = "Link copied";
      status.textContent = "Link copied.";
      clearTimeout(timer);
      timer = setTimeout(() => {
        copy.textContent = "Copy a link to this list";
        status.textContent = "";
      }, 2000);
    } catch {
      // No clipboard access: show the link so it can be copied by hand.
      status.classList.remove("sr-only");
      status.textContent = url.toString();
    }
  });
})();
