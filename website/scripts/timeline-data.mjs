// Every C# version with the .NET it came with, its runtime and its main features, for the
// version timeline on /csharp-versions/ and the version map on the home page.
//
// C# 6 to 15 come from data/csharp-features.json (release month, features). C# 1.0 to 5.0
// are not on the page, so their rows are written here. Sources: "The history of C#" on
// Microsoft Learn (release months, features) and "Releases and support for .NET" (support).
// The platform is the .NET release that shipped with the C# version; where none did, the
// Visual Studio version that shipped it. The runtime follows Milan's C#/.NET timeline:
// CLR 1.0, CLR 2.0, CLR 4, then CoreCLR from C# 7.1 and .NET Core 2.0.
import { readFileSync } from "node:fs";

const early = [
  { version: "1.0", released: "2002-01", features: ["Classes, structs and interfaces", "Delegates and events", "Attributes"], platform: [".NET Framework 1.0", "framework"], runtime: "CLR 1.0" },
  { version: "2.0", released: "2005-11", features: ["Generics", "Nullable value types", "Iterators"], platform: [".NET Framework 2.0", "framework"], runtime: "CLR 2.0" },
  { version: "3.0", released: "2007-11", features: ["LINQ", "Lambda expressions", "Extension methods"], platform: [".NET Framework 3.5", "framework"], runtime: "CLR 2.0" },
  { version: "4.0", released: "2010-04", features: ["dynamic", "Named and optional arguments"], platform: [".NET Framework 4", "framework"], runtime: "CLR 4" },
  { version: "5.0", released: "2012-08", features: ["async and await", "Caller info attributes"], platform: [".NET Framework 4.5", "framework"], runtime: "CLR 4" },
];

// The .NET release that came with each C# version on the page.
const platforms = {
  "6": [".NET Framework 4.6", "framework"],
  "7": ["Visual Studio 2017", "tools"],
  "7.1": [".NET Core 2.0", "core"],
  "7.2": ["Visual Studio 2017", "tools"],
  "7.3": [".NET Core 2.1", "core"],
  "8": [".NET Core 3.0", "core"],
};
const runtimes = { "6": "CLR 4", "7": "CLR 4" };

// Support of the .NET releases on the home page's version map, as of December 2026.
export const support = {
  ".NET 8": "LTS, ended Nov 2026",
  ".NET 9": "STS, ended Nov 2026",
  ".NET 10": "LTS, until Nov 2028",
  ".NET 11": "STS, until Nov 2028",
};

export function readTimeline(featuresPath) {
  const data = JSON.parse(readFileSync(featuresPath, "utf8"));
  const rows = [
    ...early.map((r) => ({ ...r, onPage: 0 })),
    ...data.versions.map((v) => {
      const inVersion = data.features.filter((f) => f.version === v.version);
      return {
        version: v.version,
        released: v.released,
        features: inVersion.slice(0, 3).map((f) => f.name),
        platform: platforms[v.version] ?? [v.dotnet, "net"],
        runtime: runtimes[v.version] ?? "CoreCLR",
        onPage: inVersion.length,
      };
    }),
  ];
  return rows;
}
