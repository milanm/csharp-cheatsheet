// The "What am I missing?" picker on /csharp-versions/, inlined into the page right
// after the result line, above the version timeline, so the picker and its sentence are
// in place before the first paint and nothing moves. window.cvMark, called by a one-line
// script right after the timeline, marks its rows and shows the link to share.
// Without JavaScript the picker stays hidden and the timeline shows with no marks.
// The picker never hides a row: it marks the versions after "I use", up to "Move to",
// as new for you (timeline.css draws the mark) and writes "+6 features" in their links.
// ?from=12&to=14 in the URL picks the versions, so a list can be shared as a link.
// Without to, the target is the newest version.
(() => {
  const data = JSON.parse(document.getElementById("cv-data").textContent);
  const select = document.getElementById("cv-from");
  const target = document.getElementById("cv-to");
  const targetField = document.getElementById("cv-to-field");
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

  // Only versions newer than the current one can be a target.
  function limitTarget() {
    for (const o of target.options) o.disabled = rank(o.value) <= rank(select.value);
    if (rank(target.value) <= rank(select.value)) target.value = latest;
    targetField.hidden = select.value === latest;
  }

  // The link keeps to only when it is not the newest version, so ?from= links stay short.
  function listUrl() {
    const url = new URL(location.href);
    url.searchParams.delete("from");
    url.searchParams.delete("to");
    url.searchParams.set("from", select.value);
    if (target.value !== latest && select.value !== latest) url.searchParams.set("to", target.value);
    return url;
  }

  // A version is new for you when it comes after "I use", up to "Move to".
  const isNew = (v) => select.value !== latest && rank(v) > rank(select.value) && rank(v) <= rank(target.value);

  // The timeline rows of C# 6 to 15 carry a count; C# 1.0 to 5.0 are older than any
  // version you can pick. Before the timeline is parsed there are no rows yet.
  function mark() {
    const list = document.getElementById("cv-list");
    if (!list) return;
    for (const row of list.querySelectorAll(".tl-row[data-count]")) {
      const n = Number(row.dataset.count);
      const on = isNew(row.dataset.version);
      row.classList.toggle("is-new", on);
      row.querySelector(".tl-n").textContent = `${on ? "+" : ""}${n} ${n === 1 ? "feature" : "features"}`;
    }
  }

  function show() {
    const mine = select.value;
    const goal = target.value;
    mark();
    if (mine === latest) {
      result.textContent = `You are on the newest version, so all ${total} features on this page are yours.`;
      return;
    }
    const count = data.features.filter((f) => isNew(f.version)).length;
    const fw = framework.get(goal);
    const runsOn = fw ? ` C#${nbsp}${goal} is the default when you target ${fw}.` : "";
    result.textContent =
      goal === latest
        ? `On C#${nbsp}${mine}, you miss ${count} of the ${total} features on this page. Moving to C#${nbsp}${goal} gives you all of them.${runsOn}`
        : `Moving from C#${nbsp}${mine} to C#${nbsp}${goal} gives you ${count} of the ${total} features on this page.${runsOn}`;
  }

  function changed() {
    limitTarget();
    history.replaceState(null, "", listUrl());
    show();
  }

  limitTarget();
  // A version in the URL that was ignored or changed is replaced by what the picker shows.
  if (params.has("from") || params.has("to")) history.replaceState(null, "", listUrl());
  show();
  for (const id of ["cv-picker", "cv-result"]) document.getElementById(id).hidden = false;
  // Right after the timeline and the link to share: mark the rows, show the link.
  window.cvMark = () => {
    mark();
    const share = document.getElementById("cv-share");
    if (share) share.hidden = false;
  };

  // A link to a feature (from another page or a shared URL) opens its row.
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
    if (row && !row.open) row.open = true;
  }
  // The page opens the row for a hash on load with this, right after the last row,
  // before the first paint, so nothing moves.
  window.cvOpen = openTarget;
  document.addEventListener("click", (e) => {
    const link = e.target.closest?.('a[href^="#"]');
    if (link) openTarget(link.getAttribute("href").slice(1));
  });
  addEventListener("hashchange", () => openTarget(location.hash.slice(1)));

  select.addEventListener("change", changed);
  target.addEventListener("change", changed);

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
