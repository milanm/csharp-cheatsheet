// @ts-check
import { defineConfig } from "astro/config";
import starlight from "@astrojs/starlight";
import { ExpressiveCodeTheme } from "@astrojs/starlight/expressive-code";
import { readFileSync } from "node:fs";
import { readSections, readTrack, tracks } from "./scripts/docs-model.mjs";

const sections = readSections().filter((section) => !section.isHome);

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
      // Adds the author line and the newsletter link under every page.
      components: { Footer: "./src/components/Footer.astro" },
      // Social share card. Source: og/card.html, rendered to public/og/csharp-cheatsheet.png.
      head: [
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
        { label: "Language", items: sections.map((section) => section.slug) },
        ...tracks.map((track) => ({
          label: track.label,
          items: readTrack(track.folder).map((page) => page.slug),
        })),
      ],
      tableOfContents: { minHeadingLevel: 2, maxHeadingLevel: 3 },
      customCss: [
        // Self-hosted fonts (Fontsource): DM Sans with the optical size axis, JetBrains Mono.
        "@fontsource-variable/dm-sans/opsz.css",
        "@fontsource-variable/jetbrains-mono",
        "./src/styles/brand.css",
      ],
      // Code lines don't wrap. A wrapped line pushes its trailing comment onto the next
      // line, where it reads as a comment on the next statement. Long lines scroll inside
      // the code block instead; the page itself stays within the screen width.
      expressiveCode: {
        defaultProps: { wrap: false },
        themes: [codeTheme("twwm-dark.json"), codeTheme("twwm-light.json")],
        useStarlightUiThemeColors: true,
        styleOverrides: {
          // Code gets a tighter line height than the text (Starlight uses 1.75 for both).
          codeLineHeight: "1.6",
          // No colored rule on top of the active tab: flat tabs, divided by lines.
          frames: { editorActiveTabIndicatorTopColor: "transparent" },
        },
      },
    }),
  ],
});
