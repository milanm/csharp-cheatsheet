// @ts-check
import { defineConfig } from "astro/config";
import starlight from "@astrojs/starlight";
import { ExpressiveCodeTheme } from "@astrojs/starlight/expressive-code";
import { readFileSync } from "node:fs";
import { readSections, readTrack, tracks, topicGroups } from "./scripts/docs-model.mjs";

const sections = readSections().filter((section) => !section.isHome);
// The sidebar uses the home page's topic groups, in the same order. A page that is in
// no group goes under "More", so a new page is never left out. Groups start closed;
// Starlight opens the one that holds the current page.
const grouped = new Set(topicGroups.flatMap((g) => g.items.filter((i) => typeof i === "string")));
const ungrouped = sections.map((s) => s.slug).filter((slug) => !grouped.has(slug));
const sidebarGroups = [...topicGroups, ...(ungrouped.length ? [{ label: "More", items: ungrouped }] : [])].map((g) => ({
  label: g.label,
  collapsed: true,
  items: g.items.filter((i) => typeof i === "string"),
}));

// Code colors in the brand palette: purple keywords, blue types, green strings, gray comments.
const codeTheme = (file) =>
  ExpressiveCodeTheme.fromJSONString(readFileSync(new URL(`./src/code-themes/${file}`, import.meta.url), "utf-8"));

export default defineConfig({
  site: "https://csharpcheatsheet.dev",
  integrations: [
    starlight({
      title: "C# Cheat Sheet",
      description:
        "A quick reference for modern C#, through C# 15 and .NET 11, by Tech World With Milan.",
      logo: {
        light: "./src/assets/logo-light-theme.png",
        dark: "./src/assets/logo-dark-theme.png",
        alt: "Tech World With Milan",
      },
      favicon: "/favicon.png",
      // Footer: the author line and the newsletter link under every page.
      // PageTitle: a visible path above the title on track pages.
      // SocialIcons: "Newsletter" as a word in the header, not an icon.
      components: {
        Footer: "./src/components/Footer.astro",
        Head: "./src/components/Head.astro",
        PageTitle: "./src/components/PageTitle.astro",
        SocialIcons: "./src/components/SocialIcons.astro",
      },
      // Social share card. Source: og/card.html, rendered to public/og/csharp-cheatsheet.png.
      head: [
        // Lets a search for a symbol such as ??= or => find its section (scripts/sync-docs.mjs).
        { tag: "script", attrs: { src: "/search-shortcuts.js", defer: true } },
        { tag: "meta", attrs: { property: "og:image", content: "https://csharpcheatsheet.dev/og/csharp-cheatsheet.png" } },
        { tag: "meta", attrs: { property: "og:image:width", content: "1200" } },
        { tag: "meta", attrs: { property: "og:image:height", content: "630" } },
        { tag: "meta", attrs: { property: "og:image:alt", content: "C# Cheat Sheet: C# 15 and .NET 11, at csharpcheatsheet.dev" } },
        { tag: "meta", attrs: { name: "twitter:image", content: "https://csharpcheatsheet.dev/og/csharp-cheatsheet.png" } },
        { tag: "meta", attrs: { name: "twitter:creator", content: "@milan_milanovic" } },
        { tag: "meta", attrs: { name: "author", content: "Milan Milanović" } },
      ],
      social: [
        { icon: "github", label: "GitHub", href: "https://github.com/milanm/csharp-cheatsheet" },
        { icon: "substack", label: "Newsletter", href: "https://newsletter.techworld-with-milan.com/" },
        { icon: "patreon", label: "Patreon", href: "https://www.patreon.com/techworld_with_milan" },
      ],
      sidebar: [
        { label: "Introduction", link: "/" },
        { label: "C# version history", link: "/csharp-versions/", badge: "New" },
        ...sidebarGroups,
        ...tracks.map((track) => ({
          label: track.label,
          collapsed: true,
          items: readTrack(track.folder).map((page) => page.slug),
        })),
      ],
      tableOfContents: { minHeadingLevel: 2, maxHeadingLevel: 3 },
      customCss: [
        // Self-hosted fonts (Fontsource): DM Sans with the optical size axis, JetBrains Mono.
        "@fontsource-variable/dm-sans/opsz.css",
        "@fontsource-variable/jetbrains-mono",
        // Lilita One for page titles, as in Milan's timeline graphics.
        "@fontsource/lilita-one",
        "./src/styles/tokens.css",
        "./src/styles/brand.css",
        "./src/styles/timeline.css",
      ],
      // Code lines in docs/ are at most 66 characters, and 50 in the TypeScript pairs
      // (scripts/check-examples.cs checks both), so they fit a desktop column. On a phone
      // long lines wrap; the wrapped part is indented two more spaces, so a wrapped
      // trailing comment does not read as a comment on the next line.
      expressiveCode: {
        defaultProps: { wrap: true, preserveIndent: true, hangingIndent: 2 },
        themes: [codeTheme("twwm-dark.json"), codeTheme("twwm-light.json")],
        useStarlightUiThemeColors: true,
        styleOverrides: {
          // Code gets a tighter line height than the text (Starlight uses 1.75 for both).
          codeLineHeight: "1.6",
          // A flat well, no frame: the code sits on the page like the boxes in his graphics.
          borderWidth: "0px",
          borderRadius: "10px",
          codeBackground: "var(--sl-color-gray-6)",
          codePaddingBlock: "1rem",
          codePaddingInline: "1.25rem",
          // Titles in the code frames at 15px, like the sidebar.
          uiFontSize: "0.9375rem",
          // No colored rule on top of the active tab: flat tabs, divided by lines.
          // The line under the tab bar runs under the title too.
          frames: {
            editorActiveTabIndicatorTopColor: "transparent",
            editorActiveTabIndicatorBottomColor: "var(--tw-line)",
            // The well: a shade darker than the page in both themes.
            editorBackground: "var(--sl-color-gray-6)",
            terminalBackground: "var(--sl-color-gray-6)",
            editorActiveTabBackground: "var(--sl-color-gray-6)",
            editorTabBarBackground: "var(--sl-color-black)",
          },
        },
      },
    }),
  ],
});
