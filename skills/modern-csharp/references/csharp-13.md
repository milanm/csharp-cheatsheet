# C# 13: before and after

The main features of C# 13, each with the code before it and the code with it. Every "With C# 13" example compiles with C# 13 and, where the compiler enforces the version, fails with C# 12. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

C# 13 shipped with .NET 9 and is the default C# version for .NET 9.

## Params collections

`params` now works with spans, lists and collection interfaces, not only arrays. With `params ReadOnlySpan<T>` a call can avoid allocating an array. It needs .NET Core 2.1 or later, or .NET Standard 2.1, for a span parameter (on older targets, add the System.Memory package); other collection types work on any target. The cheat sheet rates it "Use with care". Test callers before adding a `params ReadOnlySpan<T>` overload because existing expression trees can stop compiling.

Before (C# 12):

```csharp
public static class Cart
{
    public static decimal Total(params decimal[] prices)
    {
        decimal total = 0;
        foreach (var price in prices) total += price;
        return total;
    }
}
```

With C# 13:

```csharp
public static class Cart
{
    public static decimal Total(
        params ReadOnlySpan<decimal> prices)
    {
        decimal total = 0;
        foreach (var price in prices) total += price;
        return total;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/method-parameters#params-modifier)

## New lock object

Lock on a `System.Threading.Lock` instead of a plain `object`. The `lock` statement sees the type and uses its `EnterScope()` API instead of `Monitor`. It needs .NET 9 or later.

Before (C# 12):

```csharp
public class OrderCounter
{
    private readonly object _sync = new object();
    private int _count;

    public void Increment()
    {
        lock (_sync) { _count++; }
    }
}
```

With C# 13:

```csharp
using System.Threading;

public class OrderCounter
{
    private readonly Lock _sync = new();
    private int _count;

    public void Increment()
    {
        lock (_sync) { _count++; }
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock)

## Partial properties

A property can be declared `partial` in one part of a class and implemented in another. Source generators use this to write property bodies for you. The cheat sheet rates it "Rarely needed". Declare a partial property when a source generator supplies its accessors.

Before (C# 12):

```csharp
public partial class Customer
{
    // your file: only a method could be split between the parts
    public partial string GetName();
}

public partial class Customer
{
    // generated file
    private string _name = "";
    public partial string GetName() => _name;
}
```

With C# 13:

```csharp
public partial class Customer
{
    // your file
    public partial string Name { get; set; }
}

public partial class Customer
{
    // generated file
    private string _name = "";
    public partial string Name
    {
        get => _name;
        set => _name = value;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/partial-member)

## Method group natural type

`var` can infer a delegate type from a method group in more cases. The compiler now skips overloads that cannot match, such as a generic method with nothing to infer from.

Before (C# 12):

```csharp
public class Order
{
    public void Ship() { }
    public void Ship<TCarrier>(TCarrier carrier) { }

    public void Schedule(List<Action> jobs)
    {
        Action ship = Ship; // C# 12 needs the delegate type here
        jobs.Add(ship);
    }
}
```

With C# 13:

```csharp
public class Order
{
    public void Ship() { }
    public void Ship<TCarrier>(TCarrier carrier) { }

    public void Schedule(List<Action> jobs)
    {
        // the generic overload is skipped, so ship is an Action
        var ship = Ship;
        jobs.Add(ship);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-13#method-group-natural-type)

## The \e escape sequence

`\e` is the escape character (U+001B) that starts ANSI color codes in a terminal. It replaces `\x1b`, which can swallow the hex digits that follow it.

Before (C# 12):

```csharp
public static class ConsoleColors
{
    public const string Red = "\u001b[31m";
    public const string Reset = "\u001b[0m";
}
```

With C# 13:

```csharp
public static class ConsoleColors
{
    public const string Red = "\e[31m";
    public const string Reset = "\e[0m";
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/strings/#string-escape-sequences)

## Ref structs as type arguments

A type parameter can say `where T : allows ref struct`, so `Span<T>` and other ref struct types can be used as type arguments. It needs .NET 9 or later; older runtimes cannot run it. The cheat sheet rates it "Rarely needed". Use `where T : allows ref struct` when a generic API needs to accept stack-only types such as `Span<T>`.

Before (C# 12):

```csharp
public static class Measure
{
    public static int Apply<T>(T value, Func<T, int> measure) =>
        measure(value);

    // a span cannot be a type argument, so it needs its own code
    public static int SkuLength(ReadOnlySpan<char> sku) =>
        sku.Length;
}
```

With C# 13:

```csharp
public static class Measure
{
    public static int Apply<T>(T value, Func<T, int> measure)
        where T : allows ref struct =>
        measure(value);

    public static int SkuLength(ReadOnlySpan<char> sku) =>
        Apply(sku, s => s.Length);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters#allows-ref-struct)
