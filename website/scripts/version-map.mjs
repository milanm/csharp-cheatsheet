// The hand-drawn C# and .NET version map in the home page hero: the last four C# versions,
// the .NET each came with and its support, drawn with rough.js at build time (fixed seeds,
// so the drawing is the same on every build) in the style of Milan's timeline graphics.
// The output is plain SVG with no script. Chips keep their light fills with dark ink in
// both themes; the dates, spine and notes use currentColor, so they follow the theme.
import rough from "roughjs/bundled/rough.esm.js";
import { support } from "./timeline-data.mjs";

const gen = rough.generator();
const ink = "#2b3035";
const teal = "#a6c7c3";
const lilac = "#eebefa";
const months = ["", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
const esc = (s) => s.replace(/&/g, "&amp;").replace(/</g, "&lt;");

function paths(drawable, extra = "") {
  return gen
    .toPaths(drawable)
    .map((p) => `<path d="${p.d}" stroke="${p.stroke}" stroke-width="${p.strokeWidth}" fill="${p.fill ?? "none"}"${extra}/>`)
    .join("");
}
const rounded = (x, y, w, h, r) =>
  `M${x + r} ${y} H${x + w - r} Q${x + w} ${y} ${x + w} ${y + r} V${y + h - r} Q${x + w} ${y + h} ${x + w - r} ${y + h} H${x + r} Q${x} ${y + h} ${x} ${y + h - r} V${y + r} Q${x} ${y} ${x + r} ${y} Z`;

function draw(rows, g) {
  let seed = 7;
  const out = [];
  const text = (s, x, y, attrs) =>
    out.push(`<text x="${x}" y="${y}" ${Object.entries(attrs).map(([k, v]) => `${k}="${v}"`).join(" ")}>${esc(s)}</text>`);
  const box = (x, y, w, h, fill, label) => {
    out.push(paths(gen.path(rounded(x, y, w, h, 9), { fill, fillStyle: "solid", stroke: ink, strokeWidth: 1.5, roughness: 1.1, bowing: 1.2, seed: seed++ })));
    text(label, x + w / 2, y + h / 2 + 8, { "text-anchor": "middle", "font-family": "Excalifont", "font-size": g.boxFont, fill: ink });
  };
  const y0 = g.top + g.bh / 2;
  const y1 = g.top + (rows.length - 1) * g.rowH + g.bh / 2;
  // The spine is dotted, as in his timelines (toPaths drops rough.js's dash option).
  out.push(paths(gen.line(g.spine, y0, g.spine, y1, { stroke: "currentColor", strokeWidth: 1.2, roughness: 0.6, seed: seed++ }), ' stroke-dasharray="3 7"'));
  rows.forEach((r, i) => {
    const y = g.top + i * g.rowH;
    const [yy, mm] = r.released.split("-");
    const date = `${months[Number(mm)]} ${yy}`;
    if (g.dateX != null) text(date, g.dateX, y + g.bh / 2 + 6, { "text-anchor": "end", "font-family": "DM Sans Variable, DM Sans, sans-serif", "font-size": 18, "font-weight": 500, fill: "currentColor" });
    out.push(paths(gen.circle(g.spine, y + g.bh / 2, 13, { fill: teal, fillStyle: "solid", stroke: "currentColor", strokeWidth: 1.3, roughness: 0.7, seed: seed++ })));
    box(g.cx, y, g.cw, g.bh, teal, `C# ${r.version}`);
    out.push(paths(gen.line(g.cx + g.cw + 2, y + g.bh / 2, g.nx - 2, y + g.bh / 2, { stroke: "currentColor", strokeWidth: 1.3, roughness: 0.8, seed: seed++ })));
    box(g.nx, y, g.nw, g.bh, lilac, r.platform[0]);
    const note = (g.dateX == null ? `${date}. ` : "") + (support[r.platform[0]] ?? "");
    text(note, g.cx + 4, y + g.bh + 28, { "font-family": "Excalifont", "font-size": g.noteFont, fill: "currentColor" });
  });
  if (g.band != null) {
    const bh = y1 - y0 + g.bh + 44;
    const cy = g.top - 6 + bh / 2;
    out.push(`<rect x="${g.band}" y="${g.top - 6}" width="34" height="${bh}" fill="#6741d9"/>`);
    text("CoreCLR", g.band + 23, cy, { "text-anchor": "middle", "font-family": "Excalifont", "font-size": 18, fill: "#ffffff", transform: `rotate(-90 ${g.band + 23} ${cy})` });
  }
  return out.join("");
}

// Returns the two drawings (wide and phone) for the four newest rows of the timeline.
export function versionMap(timeline) {
  const rows = timeline.slice(-4);
  const label = `C# and .NET version map: ${rows.map((r) => `C# ${r.version} with ${r.platform[0]}, ${support[r.platform[0]] ?? ""}`).join("; ")}.`;
  const svg = (w, h, g, cls) =>
    `<svg class="${cls}" viewBox="0 0 ${w} ${h}" width="${w}" height="${h}" role="img" aria-label="${esc(label)}">${draw(rows, g)}</svg>`;
  const wide = svg(560, 440, { top: 10, rowH: 108, bh: 52, dateX: 96, spine: 120, cx: 148, cw: 150, nx: 330, nw: 160, band: 520, boxFont: 25, noteFont: 19 }, "vmap-wide");
  const narrow = svg(342, 432, { top: 8, rowH: 108, bh: 50, dateX: null, spine: 12, cx: 36, cw: 132, nx: 196, nw: 140, band: null, boxFont: 23, noteFont: 18 }, "vmap-narrow");
  return wide + narrow;
}
