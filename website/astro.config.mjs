// @ts-check
import { defineConfig } from "astro/config";
import starlight from "@astrojs/starlight";
import { readSections, readTrack, tracks } from "./scripts/docs-model.mjs";

const sections = readSections().filter((section) => !section.isHome);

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
      social: [
        { icon: "github", label: "GitHub", href: "https://github.com/milanm/csharp-cheatsheet" },
        { icon: "substack", label: "Newsletter", href: "https://newsletter.techworld-with-milan.com/" },
        { icon: "patreon", label: "Patreon", href: "https://www.patreon.com/techworld_with_milan" },
      ],
      sidebar: [
        { label: "Introduction", link: "/" },
        { label: "Language", items: sections.map((section) => section.slug) },
        ...tracks.map((track) => ({
          label: track.label,
          items: readTrack(track.folder).map((page) => page.slug),
        })),
      ],
      tableOfContents: { minHeadingLevel: 2, maxHeadingLevel: 3 },
      customCss: ["./src/styles/brand.css"],
      // Long comments in the snippets wrap instead of scrolling sideways.
      expressiveCode: {
        defaultProps: { wrap: true, preserveIndent: true },
        // No colored rule on top of the active tab: flat tabs, divided by lines.
        styleOverrides: { frames: { editorActiveTabIndicatorTopColor: "transparent" } },
      },
    }),
  ],
});
