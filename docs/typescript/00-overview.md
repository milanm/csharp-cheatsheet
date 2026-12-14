# C# for TypeScript developers

If you write TypeScript, you can already read most C#. Anders Hejlsberg designed both languages. They share classes, interfaces, generics, arrow functions, and `async`/`await`. Since C# 15, C# also has union types.

These pages put the same code in both languages, side by side. Each page covers one topic and links to the full C# section when you want more detail. For the short version, jump to the [quick map](#quick-map).

## The main differences

- **Types exist at run time.** TypeScript removes types when it compiles to JavaScript. In C#, `obj.GetType()`, `is` checks, and generics all work with real types while the program runs.
- **Types match by name.** In TypeScript, any object with the right shape fits an interface. In C#, a class must name the interface it implements, and two records with the same properties are still different types.
- **There are many number types.** TypeScript has `number` and `bigint`. C# has `int`, `long`, `double`, `decimal`, and more, and `7 / 2` is `3` when both sides are integers.
- **There is one null.** C# has `null` but no `undefined`. Fields start at a default value: `0`, `false`, or `null`. A local variable must get a value before you read it.
- **Code can run on more than one thread.** JavaScript runs your code on one thread. In console and server apps, .NET continues `async` code on thread pool threads, so shared state needs care.

## Quick map

| TypeScript | C# | Page |
|---|---|---|
| `let x = 1;` / `const` | `var x = 1;` / `const` or `readonly` | [Variables](01-types-and-variables.md#variables) |
| `number` | `int`, `long`, `double`, `decimal` | [Numbers](01-types-and-variables.md#numbers) |
| `` `Hello ${name}` `` | `$"Hello {name}"` | [Strings](01-types-and-variables.md#strings) |
| `interface User { name: string }` | `record User(string Name);` | [Object shapes](01-types-and-variables.md#object-shapes-interfaces-and-records) |
| `{ ...user, name: "Ana" }` | `user with { Name = "Ana" }` | [Object shapes](01-types-and-variables.md#object-shapes-interfaces-and-records) |
| `T \| undefined`, `?.`, `??` | `T?`, `?.`, `??` | [Nullable types](02-null-and-undefined.md#nullable-types) |
| `constructor(public name: string)` | `class User(string name)` (C# 12) | [Classes](03-classes-and-interfaces.md#classes) |
| `get total()` / `set total(v)` | `public decimal Total { get; set; }` | [Properties and fields](03-classes-and-interfaces.md#properties-and-fields) |
| Structural `interface` | `interface IShape` that a class names | [Interfaces](03-classes-and-interfaces.md#interfaces) |
| `T extends { length: number }` | `where T : IHasLength` | [Constraints](04-generics.md#constraints) |
| `keyof User` | `nameof(User.Name)` | [No keyof](04-generics.md#no-keyof-mapped-or-conditional-types) |
| `"active" \| "blocked"` | `enum Status { Active, Blocked }` | [String literal types](05-unions-and-narrowing.md#string-literal-types) |
| Discriminated union | `union` type (C# 15) or `closed` record (C# 15) | [Discriminated unions](05-unions-and-narrowing.md#discriminated-unions) |
| `never` exhaustiveness check | Compiler warning on a non-exhaustive `switch` | [Exhaustiveness checks](05-unions-and-narrowing.md#exhaustiveness-checks) |
| `catch (e: unknown)` with `instanceof` | `catch (JsonException e)` | [try, catch and finally](06-errors.md#try-catch-and-finally) |
| `class MyError extends Error` | `class MyException : Exception` | [Custom errors](06-errors.md#custom-errors) |
| `Promise<T>` | `Task<T>` | [Async functions](07-async-and-await.md#async-functions) |
| `Promise.all` / `Promise.race` | `Task.WhenAll` / `Task.WhenAny` | [Running tasks in parallel](07-async-and-await.md#running-tasks-in-parallel) |
| `AbortController` | `CancellationTokenSource` | [Cancellation](07-async-and-await.md#cancellation-and-timeouts) |
| `for await (...)` | `await foreach (...)` | [Async streams](07-async-and-await.md#async-streams) |
| `map` / `filter` / `reduce` | `Select` / `Where` / `Aggregate` | [Method names](08-arrays-and-linq.md#method-names) |
| `Map` / `Set` | `Dictionary<TKey, TValue>` / `HashSet<T>` | [Map and Set](08-arrays-and-linq.md#map-and-set) |
| `import { add } from "./math";` | `using MyApp.Utils;` | [Imports and namespaces](09-modules-and-packages.md#imports-and-namespaces) |
| npm, `package.json` | NuGet, `.csproj` | [Packages](09-modules-and-packages.md#packages) |
| `"strictNullChecks": true` in `tsconfig.json` | `<Nullable>enable</Nullable>` | [Project settings](09-modules-and-packages.md#project-settings) |
| `npx tsx script.ts` | `dotnet run script.cs` (.NET 10+) | [One-file scripts](09-modules-and-packages.md#one-file-scripts) |
