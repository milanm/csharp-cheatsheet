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

| TypeScript | C# |
|---|---|
| [`let x = 1;` / `const`](01-types-and-variables.md#variables) | `var x = 1;` / `const` or `readonly` |
| [`number`](01-types-and-variables.md#numbers) | `int`, `long`, `double`, `decimal` |
| [`` `Hello ${name}` ``](01-types-and-variables.md#strings) | `$"Hello {name}"` |
| [`interface User { name: string }`](01-types-and-variables.md#object-shapes-interfaces-and-records) | `record User(string Name);` |
| [`{ ...user, name: "Ana" }`](01-types-and-variables.md#object-shapes-interfaces-and-records) | `user with { Name = "Ana" }` |
| [`T \| undefined`, `?.`, `??`](02-null-and-undefined.md#nullable-types) | `T?`, `?.`, `??` |
| [`constructor(public name: string)`](03-classes-and-interfaces.md#classes) | `class User(string name)` (C# 12) |
| [`get total()` / `set total(v)`](03-classes-and-interfaces.md#properties-and-fields) | `public decimal Total { get; set; }` |
| [Structural `interface`](03-classes-and-interfaces.md#interfaces) | `interface IShape` that a class names |
| [`T extends { length: number }`](04-generics.md#constraints) | `where T : IHasLength` |
| [`keyof User`](04-generics.md#no-keyof-mapped-or-conditional-types) | `nameof(User.Name)` |
| [`"active" \| "blocked"`](05-unions-and-narrowing.md#string-literal-types) | `enum Status { Active, Blocked }` |
| [Discriminated union](05-unions-and-narrowing.md#discriminated-unions) | `union` type (C# 15) or `closed` record (C# 15) |
| [`never` exhaustiveness check](05-unions-and-narrowing.md#exhaustiveness-checks) | Compiler warning on a non-exhaustive `switch` |
| [`catch (e: unknown)` with `instanceof`](06-errors.md#try-catch-and-finally) | `catch (JsonException e)` |
| [`class MyError extends Error`](06-errors.md#custom-errors) | `class MyException : Exception` |
| [`Promise<T>`](07-async-and-await.md#async-functions) | `Task<T>` |
| [`Promise.all` / `Promise.race`](07-async-and-await.md#running-tasks-in-parallel) | `Task.WhenAll` / `Task.WhenAny` |
| [`AbortController`](07-async-and-await.md#cancellation-and-timeouts) | `CancellationTokenSource` |
| [`for await (...)`](07-async-and-await.md#async-streams) | `await foreach (...)` |
| [`map` / `filter` / `reduce`](08-arrays-and-linq.md#method-names) | `Select` / `Where` / `Aggregate` |
| [`Map` / `Set`](08-arrays-and-linq.md#map-and-set) | `Dictionary<TKey, TValue>` / `HashSet<T>` |
| [`import { add } from "./math";`](09-modules-and-packages.md#imports-and-namespaces) | `using MyApp.Utils;` |
| [npm, `package.json`](09-modules-and-packages.md#packages) | NuGet, `.csproj` |
| [`"strictNullChecks": true` in `tsconfig.json`](09-modules-and-packages.md#project-settings) | `<Nullable>enable</Nullable>` |
| [`npx tsx script.ts`](09-modules-and-packages.md#one-file-scripts) | `dotnet run script.cs` (.NET 10+) |
