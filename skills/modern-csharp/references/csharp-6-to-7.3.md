# C# 6 to 7.3: before and after

The main features of C# 6 to 7.3, each with the code before it and the code with it. Every "With C# N" example compiles with C# N and, where the compiler enforces the version, fails with the version before it. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

## C# 6

C# 6 shipped with Visual Studio 2015.

### String interpolation

Put values straight into a string with `$"...{value}..."` instead of numbered placeholders. The text reads in the same order as the output.

Before (C# 5):

```csharp
public class Order
{
    public int Id { get; set; }
    public decimal Total { get; set; }

    public string Describe()
    {
        return string.Format("Order {0} costs {1:C}", Id, Total);
    }
}
```

With C# 6:

```csharp
public class Order
{
    public int Id { get; set; }
    public decimal Total { get; set; }

    public string Describe()
    {
        return $"Order {Id} costs {Total:C}";
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/tokens/interpolated)

### Null-conditional operators

`?.` and `?[]` read a member or an element only when the object is not null, and give null otherwise. Add `??` to get a fallback value.

Before (C# 5):

```csharp
public class Address { public string City { get; set; } }
public class Customer { public Address Address { get; set; } }

public static class Labels
{
    public static string CityOf(Customer customer)
    {
        if (customer == null || customer.Address == null)
            return "Unknown";
        return customer.Address.City ?? "Unknown";
    }
}
```

With C# 6:

```csharp
public class Address { public string City { get; set; } }
public class Customer { public Address Address { get; set; } }

public static class Labels
{
    public static string CityOf(Customer customer)
    {
        return customer?.Address?.City ?? "Unknown";
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators#null-conditional-operators--and-)

### Auto-property initializers and read-only auto-properties

Give an auto-property its starting value right where you declare it. A property with only `get` can be set there or in the constructor, and nowhere else.

Before (C# 5):

```csharp
public class Order
{
    private readonly List<string> _notes = new List<string>();

    public Order()
    {
        Currency = "EUR";
    }

    public string Currency { get; set; }
    public List<string> Notes { get { return _notes; } }
}
```

With C# 6:

```csharp
public class Order
{
    public string Currency { get; set; } = "EUR";
    public List<string> Notes { get; } = new List<string>();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/auto-implemented-properties)

### Expression-bodied members

A method or read-only property that returns a single expression can use `=>` instead of a block with `return`.

Before (C# 5):

```csharp
public class Order
{
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    public decimal Total { get { return Price * Quantity; } }

    public override string ToString()
    {
        return "Order total " + Total;
    }
}
```

With C# 6:

```csharp
public class Order
{
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    public decimal Total => Price * Quantity;

    public override string ToString() => "Order total " + Total;
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-operator#expression-body-definition)

### Index initializers

Fill a dictionary, or any type with an indexer, by writing `[key] = value` inside the initializer.

Before (C# 5):

```csharp
public static class Prices
{
    public static Dictionary<string, decimal> Create()
    {
        return new Dictionary<string, decimal>
        {
            { "coffee", 2.50m },
            { "tea", 1.80m }
        };
    }
}
```

With C# 6:

```csharp
public static class Prices
{
    public static Dictionary<string, decimal> Create()
    {
        return new Dictionary<string, decimal>
        {
            ["coffee"] = 2.50m,
            ["tea"] = 1.80m
        };
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/how-to-initialize-a-dictionary-with-a-collection-initializer)

### Using static directive

Import the static members of a class once, then call them without writing the class name. The cheat sheet rates it "Use with care". Skip `using static` when the type name makes a call easier to recognize, as in `Math.Round`.

Before (C# 5):

```csharp
public static class Pricing
{
    public static decimal WithTax(decimal price, decimal taxRate)
    {
        return Math.Round(price * (1 + taxRate), 2);
    }
}
```

With C# 6:

```csharp
using static System.Math;

public static class Pricing
{
    public static decimal WithTax(decimal price, decimal taxRate)
    {
        return Round(price * (1 + taxRate), 2);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/using-directive#the-static-modifier)

### The nameof operator

`nameof` turns the name of a variable, type or member into a string at compile time. When you rename the symbol, the string changes with it.

Before (C# 5):

```csharp
public class Order
{
    public void Ship(string address)
    {
        if (address == null)
            throw new ArgumentNullException("address");
    }
}
```

With C# 6:

```csharp
public class Order
{
    public void Ship(string address)
    {
        if (address == null)
            throw new ArgumentNullException(nameof(address));
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/nameof)

## C# 7

C# 7 shipped with Visual Studio 2017.

### Tuples

Return or pass several values together without writing a class. Tuple elements can have names, and you can split a tuple back into separate variables. It needs .NET Framework 4.7 or later, .NET Core 2.0 or later, or .NET Standard 2.0 (on older targets, add the System.ValueTuple package).

Before (C# 6):

```csharp
public static class OrderStats
{
    public static Tuple<int, decimal> Summarize(
        List<decimal> prices)
    {
        return Tuple.Create(prices.Count, prices.Sum());
    }

    public static string Report(List<decimal> prices)
    {
        var stats = Summarize(prices);
        return $"{stats.Item1} orders, {stats.Item2:C}";
    }
}
```

With C# 7:

```csharp
public static class OrderStats
{
    public static (int Count, decimal Total) Summarize(
        List<decimal> prices)
    {
        return (prices.Count, prices.Sum());
    }

    public static string Report(List<decimal> prices)
    {
        var (count, total) = Summarize(prices);
        return $"{count} orders, {total:C}";
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/value-tuples)

### Type patterns with is and switch

Check the type of a value and get a typed variable in one step with `is Type name`. The same patterns work in `switch` case labels, together with `when` conditions.

Before (C# 6):

```csharp
public class Order { public decimal Total { get; set; } }
public class Refund { public decimal Amount { get; set; } }

public static class Ledger
{
    public static decimal Amount(object entry)
    {
        var order = entry as Order;
        if (order != null) return order.Total;
        var refund = entry as Refund;
        if (refund != null) return -refund.Amount;
        return 0;
    }
}
```

With C# 7:

```csharp
public class Order { public decimal Total { get; set; } }
public class Refund { public decimal Amount { get; set; } }

public static class Ledger
{
    public static decimal Amount(object entry)
    {
        if (entry is Order order) return order.Total;
        if (entry is Refund refund) return -refund.Amount;
        return 0;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/patterns/pattern-matching)

### Local functions

Declare a helper method inside another method. Only that method can call it, and the helper can use the outer method's variables.

Before (C# 6):

```csharp
public static class Invoice
{
    public static decimal Total(
        List<decimal> prices, decimal taxRate)
    {
        return prices.Sum(price => WithTax(price, taxRate));
    }

    private static decimal WithTax(decimal price, decimal taxRate)
    {
        return price * (1 + taxRate);
    }
}
```

With C# 7:

```csharp
public static class Invoice
{
    public static decimal Total(
        List<decimal> prices, decimal taxRate)
    {
        return prices.Sum(price => WithTax(price));

        decimal WithTax(decimal price) => price * (1 + taxRate);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/building-software/local-functions)

### Out variables

Declare the variable right where you pass it as an `out` argument, instead of on its own line before the call.

Before (C# 6):

```csharp
public static class QuantityParser
{
    public static int Parse(string text)
    {
        int quantity;
        if (int.TryParse(text, out quantity))
            return quantity;
        return 0;
    }
}
```

With C# 7:

```csharp
public static class QuantityParser
{
    public static int Parse(string text)
    {
        if (int.TryParse(text, out int quantity))
            return quantity;
        return 0;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/method-parameters#out-parameter-modifier)

### Ref returns and ref locals

A method can return a reference to a variable, such as an array element. The caller keeps it in a `ref` local and changes the original in place. The cheat sheet rates it "Rarely needed". Return by `ref` when callers need to modify the original value or avoid a costly struct copy.

Before (C# 6):

```csharp
public class Inventory
{
    private readonly int[] _stock = new int[10];

    public int IndexOf(int productId) =>
        productId % _stock.Length;

    public void AddStock(int productId, int amount)
    {
        int index = IndexOf(productId);
        _stock[index] += amount;
    }
}
```

With C# 7:

```csharp
public class Inventory
{
    private readonly int[] _stock = new int[10];

    public ref int StockOf(int productId) =>
        ref _stock[productId % _stock.Length];

    public void AddStock(int productId, int amount)
    {
        ref int stock = ref StockOf(productId);
        stock += amount;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/jump-statements#ref-returns)

### Throw expressions

`throw` can now be used as an expression, so it fits inside `??`, the `?:` operator and expression-bodied members.

Before (C# 6):

```csharp
public class Customer
{
    private readonly string _email;

    public Customer(string email)
    {
        if (email == null)
            throw new ArgumentNullException(nameof(email));
        _email = email;
    }
}
```

With C# 7:

```csharp
public class Customer
{
    private readonly string _email;

    public Customer(string email)
    {
        _email = email
            ?? throw new ArgumentNullException(nameof(email));
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/exception-handling-statements#the-throw-expression)

### Binary literals and digit separators

Write numbers in binary with the `0b` prefix, and put `_` between digits to make long numbers easier to read.

Before (C# 6):

```csharp
public static class Limits
{
    public const int MaxOrderValue = 1000000;
    public const byte ExpressFlag = 0x10;
}
```

With C# 7:

```csharp
public static class Limits
{
    public const int MaxOrderValue = 1_000_000;
    public const byte ExpressFlag = 0b0001_0000;
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/integral-numeric-types#integer-literals)

## C# 7.1

C# 7.1 shipped with Visual Studio 2017 15.3.

### Async Main

The `Main` method can be `async` and return `Task` or `Task<int>`, so a console app can use `await` from the first line.

Before (C# 7):

```csharp
public static class Program
{
    public static void Main()
    {
        var total = LoadTotalAsync().GetAwaiter().GetResult();
        Console.WriteLine(total);
    }

    private static Task<decimal> LoadTotalAsync() =>
        Task.FromResult(42m);
}
```

With C# 7.1:

```csharp
public static class Program
{
    public static async Task Main()
    {
        var total = await LoadTotalAsync();
        Console.WriteLine(total); // prints 42
    }

    private static Task<decimal> LoadTotalAsync() =>
        Task.FromResult(42m);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/main-command-line)

### Default literal

Write `default` without the type name when the compiler already knows the type, for example in optional parameters.

Before (C# 7):

```csharp
using System.Threading;

public class OrderRepository
{
    public Task<int> CountAsync(
        CancellationToken token = default(CancellationToken))
    {
        return Task.FromResult(0);
    }
}
```

With C# 7.1:

```csharp
using System.Threading;

public class OrderRepository
{
    public Task<int> CountAsync(CancellationToken token = default)
    {
        return Task.FromResult(0);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/default#default-literal)

## C# 7.2

C# 7.2 shipped with Visual Studio 2017 15.5.

### Private protected access modifier

A `private protected` member can be used only by derived classes that are in the same assembly. The cheat sheet rates it "Rarely needed". Use `private protected` to share a base class member with subclasses in the same assembly only.

Before (C# 7.1):

```csharp
public class Order
{
    // every class in this assembly can call it
    internal void Recalculate() { }
}

public class RushOrder : Order
{
    public void Expedite() => Recalculate();
}
```

With C# 7.2:

```csharp
public class Order
{
    // only derived classes in this assembly can call it
    private protected void Recalculate() { }
}

public class RushOrder : Order
{
    public void Expedite() => Recalculate();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/private-protected)

### Span\<T\> and ref struct

`Span<T>` points to a block of memory, such as an array or stack memory, and lets you read, write and slice it without copying. C# 7.2 added the `ref struct` rules that keep a span on the stack. It needs .NET Core 2.1 or later, or .NET Standard 2.1 (on older targets, add the System.Memory package). The cheat sheet rates it "Use with care". Use spans for zero-copy slices, keep `stackalloc` small and never carry a span across `await`.

Before (C# 7.1):

```csharp
public static class Sku
{
    public static string Reverse(string sku)
    {
        // a new heap array on every call
        char[] buffer = new char[sku.Length];
        for (int i = 0; i < sku.Length; i++)
            buffer[i] = sku[sku.Length - 1 - i];
        return new string(buffer);
    }
}
```

With C# 7.2:

```csharp
public static class Sku
{
    public static string Reverse(string sku)
    {
        // stack memory, no unsafe code; fine for a short SKU
        Span<char> buffer = stackalloc char[sku.Length];
        for (int i = 0; i < sku.Length; i++)
            buffer[i] = sku[sku.Length - 1 - i];
        return new string(buffer);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/ref-struct)

## C# 7.3

C# 7.3 shipped with Visual Studio 2017 15.7 and is the default C# version for .NET Core 2.x, .NET Standard 2.0, .NET Standard 1.x, .NET Framework.

### Enum, Delegate and unmanaged constraints

A type parameter can be limited to enums with `where T : Enum`, to delegates with `where T : Delegate` and to unmanaged types with `where T : unmanaged`. The compiler then rejects a wrong type argument, so the check at run time is not needed.

Before (C# 7.2):

```csharp
public static class Options
{
    // any struct compiles, so a wrong type fails at run time
    public static string[] For<T>() where T : struct
    {
        if (!typeof(T).IsEnum)
            throw new ArgumentException("T must be an enum");
        return Enum.GetNames(typeof(T));
    }
}
```

With C# 7.3:

```csharp
public static class Options
{
    // Options.For<int>() is now a compile error
    public static string[] For<T>() where T : struct, Enum
    {
        return Enum.GetNames(typeof(T));
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters#enum-constraints)
