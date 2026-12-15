# Modules and packages

TypeScript files import from each other. C# files don't. Every `.cs` file in a project compiles together, and namespaces group the names. npm becomes NuGet, `package.json` becomes the project file, and `tsconfig.json` settings move into that same file.

## Imports and namespaces

<div class="pair">

```ts title="math.ts"
export function add(
  a: number,
  b: number
): number {
  return a + b;
}
```

```csharp title="MathHelpers.cs"
namespace MyApp.Utils;

public static class MathHelpers
{
    public static int Add(int a, int b) => a + b;
}
```

</div>

<div class="pair">

```ts title="app.ts"
import { add } from "./math";

console.log(add(1, 2));
```

```csharp title="Program.cs"
using MyApp.Utils;

Console.WriteLine(MathHelpers.Add(1, 2));
```

</div>

- C# has no free functions. A function lives in a class, often a `static` one.
- `using static MyApp.Utils.MathHelpers;` lets you call `Add(1, 2)` directly, close to a named import.
- `global using` in one file makes a namespace visible in every file of the project.
- `internal` is the closest match to "not exported". An `internal` type is visible only inside its own assembly, which is usually one project.

## Packages

| TypeScript | C# |
|---|---|
| npm | NuGet |
| `package.json` | `MyApp.csproj` |
| `npm install zod` | `dotnet add package FluentValidation` |
| `package-lock.json` | `packages.lock.json` (opt in with `RestorePackagesWithLockFile`) |
| `node_modules` | Shared cache in `~/.nuget/packages` |
| `npm run build` | `dotnet build` |
| `npm test` | `dotnet test` |
| `npm start` | `dotnet run` |
| Workspaces in a monorepo | A solution file (`.sln` or `.slnx`) |

## Project settings

<div class="pair">

```json title="tsconfig.json"
{
  "compilerOptions": {
    "target": "ES2024",
    "strict": true,
    "noUncheckedIndexedAccess": true
  }
}
```

```xml title="MyApp.csproj"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <WarningsAsErrors>nullable</WarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference
      Include="Spectre.Console"
      Version="0.49.1" />
  </ItemGroup>
</Project>
```

</div>

`TargetFramework` picks the .NET version, and with it the C# version, so `net11.0` means C# 15. `ImplicitUsings` adds the common `using` lines, such as `System` and `System.Linq`, to every file. `WarningsAsErrors` set to `nullable` turns every nullable warning into an error, so a possible null stops the build, as `strictNullChecks` (part of `strict`) does in TypeScript. To turn every warning into an error, use `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` instead.

## One-file scripts

<div class="pair">

```ts title="TypeScript" nocheck="imports the npm package chalk"
// hello.ts. First: npm install chalk
// Run with: npx tsx hello.ts
import chalk from "chalk";

console.log(chalk.green("Hello"));
```

```csharp title="C#"
// hello.cs, run with: dotnet run hello.cs
#:package Spectre.Console@0.49.1

using Spectre.Console;

AnsiConsole.MarkupLine("[green]Hello[/]");
```

</div>

Since .NET 10, `dotnet run` runs a single `.cs` file with no project file. The `#:package` line adds the NuGet package, the job `npm install` does in TypeScript. The `using` line only lets you write shorter type names. See [File-based apps](../21-code-organization.md#file-based-apps-net-10).
