# C# 14: before and after

The main features of C# 14, each with the code before it and the code with it. Every "With C# 14" example compiles with C# 14 and, where the compiler enforces the version, fails with C# 13. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

C# 14 shipped with .NET 10 and is the default C# version for .NET 10.

## Extension members

An `extension` block can add properties, static members and operators to a type you do not own, not only instance methods.

Before (C# 13):

```csharp
public static class SequenceExtensions
{
    public static bool IsEmpty<T>(this IEnumerable<T> source) =>
        !source.Any();
}

public static class Cart
{
    public static string Status(List<decimal> prices) =>
        prices.IsEmpty() ? "Empty" : "Ready";
}
```

With C# 14:

```csharp
public static class SequenceExtensions
{
    extension<T>(IEnumerable<T> source)
    {
        public bool IsEmpty => !source.Any();
    }
}

public static class Cart
{
    public static string Status(List<decimal> prices) =>
        prices.IsEmpty ? "Empty" : "Ready";
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/extension)

## The field keyword

Inside a property accessor, `field` means the backing field that the compiler creates, so you can add logic without declaring a private field.

Before (C# 13):

```csharp
public class Customer
{
    private string _email = "";

    public string Email
    {
        get => _email;
        set => _email = value.Trim().ToLowerInvariant();
    }
}
```

With C# 14:

```csharp
public class Customer
{
    public string Email
    {
        get;
        set => field = value.Trim().ToLowerInvariant();
    } = "";
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/field)

## Null-conditional assignment

`?.` and `?[]` can now be on the left side of `=` or `+=`. The right side runs only when the target is not null. `++` and `--` do not work this way. The cheat sheet rates it "Use with care". Use `target?.Value = Compute()` only if it's safe to skip `Compute()` when `target` is null.

Before (C# 13):

```csharp
public class Order { public string Status { get; set; } = ""; }

public static class Orders
{
    public static void Cancel(Order order)
    {
        if (order is not null) order.Status = "Cancelled";
    }
}
```

With C# 14:

```csharp
public class Order { public string Status { get; set; } = ""; }

public static class Orders
{
    public static void Cancel(Order order)
    {
        order?.Status = "Cancelled";
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators#null-conditional-operators--and-)

## Modifiers on simple lambda parameters

Lambda parameters can use modifiers such as `ref`, `in`, `out` and `scoped` without writing their types. A `params` parameter still needs its type.

Before (C# 13):

```csharp
public delegate bool TryParse<T>(string text, out T result);

public static class Parsers
{
    public static readonly TryParse<decimal> Price =
        (string text, out decimal result) =>
            decimal.TryParse(text, out result);
}
```

With C# 14:

```csharp
public delegate bool TryParse<T>(string text, out T result);

public static class Parsers
{
    public static readonly TryParse<decimal> Price =
        (text, out result) => decimal.TryParse(text, out result);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-expressions#input-parameters-of-a-lambda-expression)

## Partial constructors and events

Instance constructors and events can now be `partial`, with one declaring part and one implementing part. This is mainly for source generators. The cheat sheet rates it "Rarely needed". Use a partial constructor or event to pair a declaration in your code with a source-generated implementation.

Before (C# 13):

```csharp
public partial class Order
{
    // your file: the constructor calls a hook
    // that the generator fills in
    public Order(int id) { Id = id; OnCreated(); }
    public int Id { get; }
    partial void OnCreated();
}

public partial class Order
{
    // generated file
    partial void OnCreated() { }
}
```

With C# 14:

```csharp
public partial class Order
{
    // your file
    public partial Order(int id);
    public int Id { get; }
}

public partial class Order
{
    // generated file
    public partial Order(int id) { Id = id; }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/partial-member)

## Implicit span conversions

Arrays and strings now convert to `Span<T>` and `ReadOnlySpan<T>` in more places, so you can call span extension methods directly on an array. It needs .NET Core 2.1 or later, or .NET Standard 2.1 (on older targets, add the System.Memory package). The cheat sheet rates it "Use with care". Retest interpreted expression trees after recompiling, since calls on arrays can select span overloads and fail at runtime.

Before (C# 13):

```csharp
public static class PriceMath
{
    public static int CountAbove(
        this ReadOnlySpan<decimal> prices, decimal limit)
    {
        int count = 0;
        foreach (var price in prices)
            if (price > limit) count++;
        return count;
    }

    public static int Expensive(decimal[] prices) =>
        CountAbove(prices, 100m);
}
```

With C# 14:

```csharp
public static class PriceMath
{
    public static int CountAbove(
        this ReadOnlySpan<decimal> prices, decimal limit)
    {
        int count = 0;
        foreach (var price in prices)
            if (price > limit) count++;
        return count;
    }

    public static int Expensive(decimal[] prices) =>
        prices.CountAbove(100m);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-14#implicit-span-conversions)
