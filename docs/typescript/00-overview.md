# C# for TypeScript developers

If you write TypeScript, you can already read most C#. Anders Hejlsberg designed both languages, and they share classes, interfaces, generics, arrow functions, and `async`/`await`. Since C# 15, C# also has union types.

These pages put the same code in both languages, side by side. Each page covers one topic and links to the full C# section when you want more detail.

## The main differences

- **Types exist at run time.** TypeScript removes types when it compiles to JavaScript. In C#, `obj.GetType()`, `is` checks, and generics all work with real types while the program runs.
- **Types are nominal, not structural.** In TypeScript, any object with the right shape fits an interface. In C#, a class must declare the interface it implements, and two records with the same properties are still different types.
- **There are many number types.** TypeScript has `number` and `bigint`. C# has `int`, `long`, `double`, `decimal`, and more, and `7 / 2` is `3` when both sides are integers.
- **There is one null.** C# has `null` but no `undefined`. Fields and variables start at a default value: `0`, `false`, or `null`.
- **The code runs on many threads.** JavaScript runs your code on one thread. .NET runs `async` continuations on a thread pool, so shared state needs care.

## Quick map

| TypeScript | C# | Page |
|---|---|---|
| `let x = 1;` / `const` | `var x = 1;` / `const` or `readonly` | [Types and variables](01-types-and-variables.md) |
| `number` | `int`, `long`, `double`, `decimal` | [Types and variables](01-types-and-variables.md) |
| `` `Hello ${name}` `` | `$"Hello {name}"` | [Types and variables](01-types-and-variables.md) |
| `interface User { name: string }` | `record User(string Name);` | [Types and variables](01-types-and-variables.md) |
| `{ ...user, name: "Ana" }` | `user with { Name = "Ana" }` | [Types and variables](01-types-and-variables.md) |
| `T \| undefined`, `?.`, `??` | `T?`, `?.`, `??` | [Null and undefined](02-null-and-undefined.md) |
| `"active" \| "blocked"` | `enum Status { Active, Blocked }` | [Unions and narrowing](03-unions-and-narrowing.md) |
| Discriminated union | `union` type (C# 15) or `closed` record (C# 15) | [Unions and narrowing](03-unions-and-narrowing.md) |
| `never` exhaustiveness check | Compiler warning on a non-exhaustive `switch` | [Unions and narrowing](03-unions-and-narrowing.md) |
| `Promise<T>` | `Task<T>` | [Async and await](04-async-and-await.md) |
| `Promise.all` / `Promise.race` | `Task.WhenAll` / `Task.WhenAny` | [Async and await](04-async-and-await.md) |
| `AbortController` | `CancellationTokenSource` | [Async and await](04-async-and-await.md) |
| `for await (...)` | `await foreach (...)` | [Async and await](04-async-and-await.md) |
| `map` / `filter` / `reduce` | `Select` / `Where` / `Aggregate` | [Arrays and LINQ](05-arrays-and-linq.md) |
| `Map` / `Set` | `Dictionary<TKey, TValue>` / `HashSet<T>` | [Arrays and LINQ](05-arrays-and-linq.md) |
| `import { add } from "./math";` | `using MyApp.Math;` | [Modules and packages](06-modules-and-packages.md) |
| npm, `package.json` | NuGet, `.csproj` | [Modules and packages](06-modules-and-packages.md) |
| `"strict": true` in `tsconfig.json` | `<Nullable>enable</Nullable>` | [Modules and packages](06-modules-and-packages.md) |
| `npx tsx script.ts` | `dotnet run script.cs` (.NET 10+) | [Modules and packages](06-modules-and-packages.md) |
