# C# 15: before and after

The main features of C# 15, each with the code before it and the code with it. Every "With C# 15" example compiles with C# 15 and, where the compiler enforces the version, fails with C# 14. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

C# 15 shipped with .NET 11 and is the default C# version for .NET 11.

## Union types

A `union` declares a type whose value is exactly one of a fixed list of case types. A `switch` over a union that misses a case gets a compiler warning. It needs .NET 11 or later. The cheat sheet rates it "Use with care". Handle `null` if a `default` union can reach your switch, even when every declared case is non-nullable.

Before (C# 14):

```csharp
public record CardPayment(string Last4, decimal Amount);
public record CashPayment(decimal Amount);

public static class Payments
{
    public static decimal AmountOf(object payment) =>
        payment switch
        {
            CardPayment card => card.Amount,
            CashPayment cash => cash.Amount,
            // any other object can get here
            _ => throw new ArgumentException("Unknown payment")
        };
}
```

With C# 15:

```csharp
public record CardPayment(string Last4, decimal Amount);
public record CashPayment(decimal Amount);
public union Payment(CardPayment, CashPayment);

public static class Payments
{
    // both cases are handled, so there is no default arm
    public static decimal AmountOf(Payment payment) =>
        payment switch
        {
            CardPayment card => card.Amount,
            CashPayment cash => cash.Amount
        };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union)

## Closed hierarchies

Only the declaring assembly can derive from a `closed` class, so the compiler knows every direct subclass and a `switch` over them needs no default arm. A `closed` class is also abstract. It needs .NET 11 or later.

Before (C# 14):

```csharp
public abstract record OrderState;
public record Pending : OrderState;
public record Shipped(string TrackingCode) : OrderState;

public static class Tracking
{
    public static string Describe(OrderState state) =>
        state switch
        {
            Pending => "Waiting",
            Shipped s => $"Shipped, tracking {s.TrackingCode}",
            // other assemblies can add states
            _ => throw new InvalidOperationException()
        };
}
```

With C# 15:

```csharp
public closed record OrderState;
public record Pending : OrderState;
public record Shipped(string TrackingCode) : OrderState;

public static class Tracking
{
    public static string Describe(OrderState state) =>
        state switch
        {
            Pending => "Waiting",
            Shipped s => $"Shipped, tracking {s.TrackingCode}"
        };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/closed)

## Collection expression arguments

Start a collection expression with `with(...)` to pass arguments to the collection's constructor, such as a capacity or a comparer.

Before (C# 14):

```csharp
public static class Tags
{
    public static HashSet<string> Create(string[] tags)
    {
        var set = new HashSet<string>(
            tags, StringComparer.OrdinalIgnoreCase);
        set.Add("all");
        return set;
    }
}
```

With C# 15:

```csharp
public static class Tags
{
    public static HashSet<string> Create(string[] tags) =>
        [with(StringComparer.OrdinalIgnoreCase), .. tags, "all"];
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions#collection-expression-arguments)

## Extension indexers

An `extension` block can now declare an indexer, so you can use `[]` on a type you do not own. The cheat sheet rates it "Use with care". Reserve `[]` for cheap lookups and use a named method if finding an element requires scanning the sequence.

Before (C# 14):

```csharp
using System.Text.Json;

public static class Orders
{
    public static string? CustomerName(JsonElement order) =>
        order.GetProperty("customer")
            .GetProperty("name")
            .GetString();
}
```

With C# 15:

```csharp
using System.Text.Json;

public static class JsonElementExtensions
{
    extension(JsonElement element)
    {
        public JsonElement this[string name] =>
            element.GetProperty(name);
    }
}

public static class Orders
{
    public static string? CustomerName(JsonElement order) =>
        order["customer"]["name"].GetString();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/extension#extension-indexers)

## Labeled break and continue

`break` and `continue` can name the label of an outer loop, so you can leave nested loops without a flag variable or `goto`.

Before (C# 14):

```csharp
public static class Warehouse
{
    public static string FindEmpty(bool[][] taken)
    {
        string result = "full";
        bool found = false;
        for (int row = 0; row < taken.Length && !found; row++)
            for (int slot = 0; slot < taken[row].Length; slot++)
                if (!taken[row][slot])
                {
                    result = $"{row}/{slot}";
                    found = true;
                    break;
                }
        return result;
    }
}
```

With C# 15:

```csharp
public static class Warehouse
{
    public static string FindEmpty(bool[][] taken)
    {
        string result = "full";
        rows: for (int row = 0; row < taken.Length; row++)
            for (int slot = 0; slot < taken[row].Length; slot++)
                if (!taken[row][slot])
                {
                    result = $"{row}/{slot}";
                    break rows;
                }
        return result;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/jump-statements)
