---
name: modern-csharp
description: Use for any C# work, such as writing, reviewing, refactoring or fixing C# code, editing .cs or .csproj files, or working in a .NET or ASP.NET Core project, even for a small edit. It tells you how to find the project's C# version from LangVersion or the target framework, so you never use a feature above it. It shows the syntax of the main C# 14 and C# 15 features (extension members, the field keyword, null-conditional assignment, modifiers on simple lambda parameters, partial constructors and events, implicit span conversions, union types, closed hierarchies, collection expression arguments, extension indexers, labeled break and continue). C# 14 and C# 15 are newer than the training data of most models.
license: Apache-2.0
metadata:
  author: Milan Milanović
  version: "2.0"
  generated: "2026-12-15"
---

# Modern C#

Write C# in the newest form that the project's C# version allows, and never newer. Your training data likely ends before C# 14 and C# 15, so this file shows the code of the main features they added. It comes from the C# Cheat Sheet by Milan Milanović (https://csharpcheatsheet.dev/csharp-versions/), and every example compiles on its C# version in CI.

If the project or the installed .NET SDK is newer than C# 15 and .NET 11, this copy of the skill is out of date. Tell the developer that a newer version of the skill can be installed.

## Step 1: find the project's C# version

1. Look for `<LangVersion>` in the .csproj file, in Directory.Build.props and Directory.Build.targets, and in any .props or .targets file they import.
2. If `<LangVersion>` is a number, that is the version. If it is missing, the target framework decides (table below). If it is `latest`, `latestMajor`, `default` or `preview`, the compiler uses the newest version it knows, whatever the target framework. In that case, use the version from the table and ask the developer before you use anything newer.
3. Find the target framework in `<TargetFramework>`. With `<TargetFrameworks>` (several targets), use the lowest C# version of the listed frameworks. A `<LangVersion>` inside a condition on the target framework applies only to that target.
4. In a file-based app (one .cs file that runs with `dotnet run app.cs`), look for `#:property LangVersion=...` and `#:property TargetFramework=...` at the top of the file, and for a Directory.Build.props file in its folder or a parent folder. Without them, the app targets the newest .NET of the installed SDK.

A target framework with an operating system part, such as `net10.0-windows`, has the same default as `net10.0`. A name without a dot, such as `net48`, is .NET Framework.

| Target framework | In the project file | Default C# version |
| --- | --- | --- |
| .NET 11 | `net11.0` | 15 |
| .NET 10 | `net10.0` | 14 |
| .NET 9 | `net9.0` | 13 |
| .NET 8 | `net8.0` | 12 |
| .NET 7 | `net7.0` | 11 |
| .NET 6 | `net6.0` | 10 |
| .NET 5 | `net5.0` | 9 |
| .NET Core 3.x | `netcoreapp3.0`, `netcoreapp3.1` | 8 |
| .NET Core 2.x | `netcoreapp2.0`, `netcoreapp2.1`, `netcoreapp2.2` | 7.3 |
| .NET Standard 2.1 | `netstandard2.1` | 8 |
| .NET Standard 2.0 | `netstandard2.0` | 7.3 |
| .NET Standard 1.x | `netstandard1.0` to `netstandard1.6` | 7.3 |
| .NET Framework | `net20` to `net481`, such as `net48` or `net472` | 7.3 |

## Step 2: check what the target framework can run

Some features also need types or runtime support that older frameworks do not have. Their entry says "It needs ...". If the project targets an older framework than that, do not use the feature, unless the entry names a package for older targets and the project already has it. Do not add a package on your own. For multi-targeted projects, the oldest target decides.

If `<LangVersion>` is higher than the framework's default, the developer chose that version. Use features up to it, except those that need more than the target framework has.

## Step 3: write the code

- Never use a feature newer than the project's C# version. Do not change `<LangVersion>` or the target framework on your own. If a newer feature would help, say so and let the developer decide.
- In new code, prefer the newest form that does the same job and that the project's C# version and target framework allow.
- In existing code, follow the style the file already uses, unless you were asked to modernize it. Do not rewrite working code only to use a newer feature.

## C# 14

C# 14 shipped with .NET 10 and is the default C# version for .NET 10.

### Extension members

An `extension` block can add properties, static members and operators to a type you do not own, not only instance methods.

```csharp
List<decimal> prices = [];
bool empty = prices.IsEmpty;
IEnumerable<int> none = IEnumerable<int>.Empty;

public static class SequenceExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        // an extension property, and a static extension member
        public bool IsEmpty => !source.Any();
        public static IEnumerable<T> Empty => [];
    }
}
```

### The field keyword

Inside a property accessor, `field` means the backing field that the compiler creates, so you can add logic without declaring a private field.

```csharp
public class Customer
{
    // field is the backing field the compiler creates
    public string Email
    {
        get;
        set => field = value.Trim().ToLowerInvariant();
    } = "";
}
```

### Null-conditional assignment

`?.` and `?[]` can now be on the left side of `=` or `+=`. The right side runs only when the target is not null. `++` and `--` do not work this way. The cheat sheet rates it "Use with care". Use `target?.Value = Compute()` only if it's safe to skip `Compute()` when `target` is null.

```csharp
Order? order = null;
string[]? tags = null;
// each right side runs only when the target is not null
order?.Status = "Cancelled";
order?.Total += 10m;
tags?[0] = "sale";

public class Order
{
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
}
```

### Modifiers on simple lambda parameters

Lambda parameters can use modifiers such as `ref`, `in`, `out` and `scoped` without writing their types. A `params` parameter still needs its type.

```csharp
TryParse<decimal> parse =
    (text, out result) => decimal.TryParse(text, out result);

delegate bool TryParse<T>(string text, out T result);
```

### Partial constructors and events

Instance constructors and events can now be `partial`, with one declaring part and one implementing part. This is mainly for source generators. The cheat sheet rates it "Rarely needed". Use a partial constructor or event to pair a declaration in your code with a source-generated implementation.

```csharp
public partial class Order
{
    // declaring parts, in your code
    public partial Order(int id);
    public partial event Action Changed;
}

public partial class Order
{
    // implementing parts, usually from a source generator
    public partial Order(int id) => Id = id;
    public partial event Action Changed { add { } remove { } }
    public int Id { get; }
}
```

### Implicit span conversions

Arrays and strings now convert to `Span<T>` and `ReadOnlySpan<T>` in more places, so you can call span extension methods directly on an array. It needs .NET Core 2.1 or later, or .NET Standard 2.1 (on older targets, add the System.Memory package). The cheat sheet rates it "Use with care". Retest interpreted expression trees after recompiling, since calls on arrays can select span overloads and fail at runtime.

```csharp
decimal[] prices = [120m, 80m, 300m];
// the array converts to ReadOnlySpan<decimal>, no AsSpan()
int expensive = prices.CountAbove(100m);

public static class PriceMath
{
    public static int CountAbove(
        this ReadOnlySpan<decimal> prices, decimal limit)
    {
        int count = 0;
        foreach (var price in prices) if (price > limit) count++;
        return count;
    }
}
```

## C# 15

C# 15 shipped with .NET 11 and is the default C# version for .NET 11.

### Union types

A `union` declares a type whose value is exactly one of a fixed list of case types. A `switch` over a union that misses a case gets a compiler warning. It needs .NET 11 or later. The cheat sheet rates it "Use with care". Handle `null` if a `default` union can reach your switch, even when every declared case is non-nullable.

```csharp
Payment payment = new CashPayment(20m);

public record CardPayment(string Last4, decimal Amount);
public record CashPayment(decimal Amount);
public union Payment(CardPayment, CashPayment);

public static class Payments
{
    // every case is handled, so there is no default arm
    public static decimal AmountOf(Payment payment) => payment switch
    {
        CardPayment card => card.Amount,
        CashPayment cash => cash.Amount
    };
}
```

### Closed hierarchies

Only the declaring assembly can derive from a `closed` class, so the compiler knows every direct subclass and a `switch` over them needs no default arm. A `closed` class is also abstract. It needs .NET 11 or later.

```csharp
public closed record OrderState;
public record Pending : OrderState;
public record Shipped(string TrackingCode) : OrderState;

public static class Tracking
{
    // the compiler knows every subclass, so there is no default arm
    public static string Describe(OrderState state) => state switch
    {
        Pending => "Waiting",
        Shipped s => $"Shipped, tracking {s.TrackingCode}"
    };
}
```

### Collection expression arguments

Start a collection expression with `with(...)` to pass arguments to the collection's constructor, such as a capacity or a comparer.

```csharp
string[] tags = ["sale", "Sale", "new"];
HashSet<string> unique = [with(StringComparer.OrdinalIgnoreCase), .. tags];
List<int> ids = [with(capacity: 1000)];
```

### Extension indexers

An `extension` block can now declare an indexer, so you can use `[]` on a type you do not own. The cheat sheet rates it "Use with care". Reserve `[]` for cheap lookups and use a named method if finding an element requires scanning the sequence.

```csharp
using System.Text.Json;

public static class JsonElementExtensions
{
    extension(JsonElement element)
    {
        public JsonElement this[string name] =>
            element.GetProperty(name);
    }

    // order["customer"]["name"] instead of two GetProperty calls
    public static string? CustomerName(JsonElement order) =>
        order["customer"]["name"].GetString();
}
```

### Labeled break and continue

`break` and `continue` can name the label of an outer loop, so you can leave nested loops without a flag variable or `goto`.

```csharp
string[][] rows = [["a", "b"], ["", "c"], ["d", "STOP"]];
outer: foreach (string[] row in rows)
{
    foreach (string cell in row)
    {
        if (cell == "") continue outer;   // go to the next row
        if (cell == "STOP") break outer;  // leave both loops
        Console.WriteLine(cell);
    }
}
```

## C# 12 and C# 13

This part has one line for each main feature, and the code is in the reference files below.

### C# 12

- **Collection expressions**: Create arrays, lists, spans and other collections with `[a, b, c]`, and spread another collection into it with `..`.
- **Primary constructors**: Put constructor parameters right after the class or struct name and use them anywhere in the type. The cheat sheet rates it "Use with care". A captured constructor parameter can change, so copy it to a `readonly` field if reassignment would be a bug.
- **Alias any type**: A `using` alias can now name any type, such as a tuple or an array, not only a named class. The cheat sheet rates it "Use with care". Use an alias for readability and a distinct type if the compiler must catch mixed-up values.
- **Default lambda parameters**: Lambda parameters can have default values, the same way method parameters can. The cheat sheet rates it "Rarely needed". Let `var` infer the delegate type so callers can omit arguments with default values.
- **Inline arrays**: Mark a struct with `[InlineArray(n)]` to get a fixed-size buffer of n elements stored inside the struct, without `unsafe` code. It needs .NET 8 or later; older runtimes cannot run it. The cheat sheet rates it "Rarely needed". Use inline arrays for small, fixed-size buffers when a separate array allocation is too costly.

### C# 13

- **Params collections**: `params` now works with spans, lists and collection interfaces, not only arrays. With `params ReadOnlySpan<T>` a call can avoid allocating an array. It needs .NET Core 2.1 or later, or .NET Standard 2.1, for a span parameter (on older targets, add the System.Memory package); other collection types work on any target. The cheat sheet rates it "Use with care". Test callers before adding a `params ReadOnlySpan<T>` overload because existing expression trees can stop compiling.
- **New lock object**: Lock on a `System.Threading.Lock` instead of a plain `object`. The `lock` statement sees the type and uses its `EnterScope()` API instead of `Monitor`. It needs .NET 9 or later.
- **Partial properties**: A property can be declared `partial` in one part of a class and implemented in another. Source generators use this to write property bodies for you. The cheat sheet rates it "Rarely needed". Declare a partial property when a source generator supplies its accessors.
- **Method group natural type**: `var` can infer a delegate type from a method group in more cases. The compiler now skips overloads that cannot match, such as a generic method with nothing to infer from.
- **The \e escape sequence**: `\e` is the escape character (U+001B) that starts ANSI color codes in a terminal. It replaces `\x1b`, which can swallow the hex digits that follow it.
- **Ref structs as type arguments**: A type parameter can say `where T : allows ref struct`, so `Span<T>` and other ref struct types can be used as type arguments. It needs .NET 9 or later; older runtimes cannot run it. The cheat sheet rates it "Rarely needed". Use `where T : allows ref struct` when a generic API needs to accept stack-only types such as `Span<T>`.

## Older versions and the full before and after

Models know C# 6 to 11 well, so this file leaves them out. Each reference file has the code before and after each main feature of its version.

- [references/csharp-15.md](references/csharp-15.md): read it when you change older code into a C# 15 feature and want the code before and after.
- [references/csharp-14.md](references/csharp-14.md): read it when you change older code into a C# 14 feature and want the code before and after.
- [references/csharp-13.md](references/csharp-13.md): read it before you write a C# 13 feature whose syntax you are not sure of.
- [references/csharp-12.md](references/csharp-12.md): read it before you write a C# 12 feature whose syntax you are not sure of.
- [references/csharp-8-to-11.md](references/csharp-8-to-11.md): read it when the project is on C# 8 to 11 (.NET Core 3.x, .NET Standard 2.1, .NET 5, .NET 6, .NET 7) and you need to check which forms it allows.
- [references/csharp-6-to-7.3.md](references/csharp-6-to-7.3.md): read it when the project is on C# 6 to 7.3 (.NET Core 2.x, .NET Standard 2.0, .NET Standard 1.x, .NET Framework) and you need to check which forms it allows.
