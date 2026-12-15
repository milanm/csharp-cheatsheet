# C# 12: before and after

The main features of C# 12, each with the code before it and the code with it. Every "With C# 12" example compiles with C# 12 and, where the compiler enforces the version, fails with C# 11. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

C# 12 shipped with .NET 8 and is the default C# version for .NET 8.

## Collection expressions

Create arrays, lists, spans and other collections with `[a, b, c]`, and spread another collection into it with `..`.

Before (C# 11):

```csharp
public static class Menu
{
    public static List<string> Drinks(string[] specials)
    {
        var drinks = new List<string> { "Coffee", "Tea" };
        drinks.AddRange(specials);
        return drinks;
    }
}
```

With C# 12:

```csharp
public static class Menu
{
    public static List<string> Drinks(string[] specials) =>
        ["Coffee", "Tea", .. specials];
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)

## Primary constructors

Put constructor parameters right after the class or struct name and use them anywhere in the type. The cheat sheet rates it "Use with care". A captured constructor parameter can change, so copy it to a `readonly` field if reassignment would be a bug.

Before (C# 11):

```csharp
public interface IOrderRepository
{
    decimal TotalFor(int orderId);
}

public class OrderService
{
    private readonly IOrderRepository _repository;

    public OrderService(IOrderRepository repository)
    {
        _repository = repository;
    }

    public decimal Total(int orderId) =>
        _repository.TotalFor(orderId);
}
```

With C# 12:

```csharp
public interface IOrderRepository
{
    decimal TotalFor(int orderId);
}

public class OrderService(IOrderRepository repository)
{
    public decimal Total(int orderId) =>
        repository.TotalFor(orderId);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/instance-constructors#primary-constructors)

## Alias any type

A `using` alias can now name any type, such as a tuple or an array, not only a named class. The cheat sheet rates it "Use with care". Use an alias for readability and a distinct type if the compiler must catch mixed-up values.

Before (C# 11):

```csharp
public static class Geo
{
    public static double Distance(
        (double Lat, double Lng) from,
        (double Lat, double Lng) to) =>
        Math.Sqrt(
            Math.Pow(to.Lat - from.Lat, 2) +
            Math.Pow(to.Lng - from.Lng, 2));
}
```

With C# 12:

```csharp
using Location = (double Lat, double Lng);

public static class Geo
{
    public static double Distance(Location from, Location to) =>
        Math.Sqrt(
            Math.Pow(to.Lat - from.Lat, 2) +
            Math.Pow(to.Lng - from.Lng, 2));
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/using-directive#the-using-alias)

## Default lambda parameters

Lambda parameters can have default values, the same way method parameters can. The cheat sheet rates it "Rarely needed". Let `var` infer the delegate type so callers can omit arguments with default values.

Before (C# 11):

```csharp
public static class Pricing
{
    public static decimal Example()
    {
        Func<decimal, decimal, decimal> withTax =
            (price, rate) => price * (1 + rate);
        return withTax(100m, 0.20m);
    }
}
```

With C# 12:

```csharp
public static class Pricing
{
    public static decimal Example()
    {
        var withTax = (decimal price, decimal rate = 0.20m) =>
            price * (1 + rate);
        return withTax(100m); // returns 120.00
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-expressions#input-parameters-of-a-lambda-expression)

## Inline arrays

Mark a struct with `[InlineArray(n)]` to get a fixed-size buffer of n elements stored inside the struct, without `unsafe` code. It needs .NET 8 or later; older runtimes cannot run it. The cheat sheet rates it "Rarely needed". Use inline arrays for small, fixed-size buffers when a separate array allocation is too costly.

Before (C# 11):

```csharp
public unsafe struct RecentPrices
{
    // needs unsafe code and works only with primitive types
    private fixed int _cents[5];

    public int First() => _cents[0];
}
```

With C# 12:

```csharp
using System.Runtime.CompilerServices;

[InlineArray(5)]
public struct RecentPrices
{
    // repeated 5 times in memory, not limited to primitive types
    private decimal _element;

    public decimal First() => this[0];
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/struct#inline-arrays)
