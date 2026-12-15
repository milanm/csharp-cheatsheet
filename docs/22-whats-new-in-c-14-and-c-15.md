<div id="whats-new-in-c-14-and-c-15"></div>

# What's new in C# 14 and C# 15

A quick index of the newest language features, with links to where each one is covered in this sheet.

## C# 14 (.NET 10, released November 2025)

| Feature | One-liner |
|---|---|
| [Extension members](#extension-members-c-14) | `extension(T receiver) { ... }` blocks with extension properties, static members, and operators |
| [`field` keyword](#properties-and-indexers) | Access the auto-generated backing field inside a property accessor |
| [Null-conditional assignment](#control-flow) | `customer?.Order = value;` and `?.` with compound assignment |
| [`nameof` unbound generics](#basic-types-and-literals) | `nameof(List<>)` evaluates to `"List"` |
| [First-class spans](#collection-expressions-c-12) | Implicit conversions among `T[]`, `Span<T>`, `ReadOnlySpan<T>`; spans as extension receivers |
| [Lambda parameter modifiers](#lambda-expressions) | `(text, out result) => ...` without parameter types |
| [Partial constructors and events](#partial-classes-and-members) | Complete the partial member story for source generators |
| [User-defined compound assignment](#operator-overloading-1) | Instance `operator +=` and `operator ++` that mutate in place |
| [File-based app directives](#file-based-apps-net-10) | `#:package`, `#:sdk`, `#:property`, `#:project` |

## C# 15 (.NET 11, released November 2026)

| Feature | One-liner |
|---|---|
| [Union types](#closed-hierarchies-and-union-types-c-15) | `public union Pet(Cat, Dog, Bird);` with exhaustive `switch` |
| [Closed hierarchies](#closed-hierarchies-and-union-types-c-15) | `closed` classes with a fixed set of subclasses per assembly |
| [Extension indexers](#extension-members-c-14) | `this[int i]` inside an `extension` block |
| [Labeled `break` and `continue`](#loops) | `break outer;` from a nested loop |
| [Collection expression arguments](#collection-expressions-c-12) | `[with(capacity: 10), .. items]` |
| [Memory safety, step one (preview)](#unsafe-code) | Pointers and `fixed` without `unsafe`; `unsafe(expr)` |
| [Static interface members on older runtimes](#interfaces) | Non-virtual `static` members in interfaces, even without runtime support for default interface methods |
| [File-based app updates (.NET 11 SDK)](#file-based-apps-net-10) | `#:include`, quoted directive values |

**Additional resources:**

- [What's new in C# 14 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14)
- [What's new in C# 15 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15)
- [What's new in C# 13 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)
- [C# language feature status (Roslyn)](https://github.com/dotnet/roslyn/blob/main/docs/Language%20Feature%20Status.md)
- [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)

