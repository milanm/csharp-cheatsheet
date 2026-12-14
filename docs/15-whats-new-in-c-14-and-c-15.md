<div id="whats-new-in-c-14-and-c-15"></div>

# What's new in C# 14 and C# 15

A quick index of the newest language features, with links to where each one is covered in this sheet.

**C# 14 (.NET 10, released November 2025)**

| Feature | One-liner | Covered in |
|---|---|---|
| Extension members | `extension(T receiver) { ... }` blocks with extension properties, static members, and operators | [Extension members](#extension-members-c-14) |
| `field` keyword | Access the auto-generated backing field inside a property accessor | [Properties and indexers](#properties-and-indexers) |
| Null-conditional assignment | `customer?.Order = value;` and `?.` with compound assignment | [Control flow](#control-flow) |
| `nameof` unbound generics | `nameof(List<>)` evaluates to `"List"` | [Basic types and literals](#basic-types-and-literals) |
| First-class spans | Implicit conversions among `T[]`, `Span<T>`, `ReadOnlySpan<T>`; spans as extension receivers | [Collection expressions](#collection-expressions-c-12) |
| Lambda parameter modifiers | `(text, out result) => ...` without parameter types | [Lambda expressions](#lambda-expressions) |
| Partial constructors and events | Complete the partial member story for source generators | [Partial classes and members](#partial-classes-and-members) |
| User-defined compound assignment | Instance `operator +=` and `operator ++` that mutate in place | [Operator overloading](#operator-overloading) |
| File-based app directives | `#:package`, `#:sdk`, `#:property`, `#:project` | [File-based apps](#file-based-apps-net-10) |

**C# 15 (.NET 11, released November 2026)**

| Feature | One-liner | Covered in |
|---|---|---|
| Union types | `public union Pet(Cat, Dog, Bird);` with exhaustive `switch` | [Closed hierarchies and union types](#closed-hierarchies-and-union-types-c-15) |
| Closed hierarchies | `closed` classes with a fixed set of subclasses per assembly | [Closed hierarchies and union types](#closed-hierarchies-and-union-types-c-15) |
| Extension indexers | `this[int i]` inside an `extension` block | [Extension members](#extension-members-c-14) |
| Labeled `break` and `continue` | `break outer;` from a nested loop | [Loops](#loops) |
| Collection expression arguments | `[with(capacity: 10), .. items]` | [Collection expressions](#collection-expressions-c-12) |
| Memory safety, step one (preview) | Pointers and `fixed` without `unsafe`; `unsafe(expr)` | [Unsafe code](#unsafe-code) |
| Static interface members on older runtimes | Non-virtual `static` members in interfaces, even without runtime support for default interface methods | [Interfaces](#interfaces) |
| File-based app updates (.NET 11 SDK) | `#:include`, quoted directive values | [File-based apps](#file-based-apps-net-10) |

**Additional resources:**

- [What's new in C# 14 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14)
- [What's new in C# 15 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-15)
- [What's new in C# 13 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13)
- [C# language feature status (Roslyn)](https://github.com/dotnet/roslyn/blob/main/docs/Language%20Feature%20Status.md)
- [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)

