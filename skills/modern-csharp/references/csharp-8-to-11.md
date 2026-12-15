# C# 8 to 11: before and after

The main features of C# 8 to 11, each with the code before it and the code with it. Every "With C# N" example compiles with C# N and, where the compiler enforces the version, fails with the version before it. Part of the [modern-csharp skill](../SKILL.md). Generated from data/csharp-features.json in https://github.com/milanm/csharp-cheatsheet; do not edit by hand.

## C# 8

C# 8 shipped with .NET Core 3.0 and is the default C# version for .NET Core 3.x, .NET Standard 2.1.

### Nullable reference types

With the nullable context on, `string` means the value should not be null and `string?` means it can be null. The compiler then warns when code uses a value that can be null without a check.

Before (C# 7.3):

```csharp
public class Customer
{
    public string Name { get; set; } = "";

    // can be null, but only this comment says so
    public string MiddleName { get; set; }

    public int MiddleNameLength() => MiddleName?.Length ?? 0;
}
```

With C# 8:

```csharp
#nullable enable
public class Customer
{
    public string Name { get; set; } = "";
    public string? MiddleName { get; set; }

    public int MiddleNameLength() => MiddleName?.Length ?? 0;
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/nullable-reference-types)

### Null-coalescing assignment

`x ??= value` assigns `value` only when `x` is null. It is a short form of `x = x ?? value`.

Before (C# 7.3):

```csharp
public class Order
{
    private List<string> _notes;

    public void AddNote(string note)
    {
        if (_notes == null) _notes = new List<string>();
        _notes.Add(note);
    }
}
```

With C# 8:

```csharp
public class Order
{
    private List<string> _notes;

    public void AddNote(string note)
    {
        _notes ??= new List<string>();
        _notes.Add(note);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/null-coalescing-operator)

### Switch expressions

A `switch` expression maps a value to a result with short arms. Arms can match types, properties and constants, and `_` catches everything else.

Before (C# 7.3):

```csharp
public class Car { public int Passengers { get; set; } }

public static class Toll
{
    public static decimal For(object vehicle)
    {
        switch (vehicle)
        {
            case Car car when car.Passengers == 0:
                return 2.50m;
            case Car car:
                return 2.00m;
            default:
                throw new ArgumentException("Unknown vehicle");
        }
    }
}
```

With C# 8:

```csharp
public class Car { public int Passengers { get; set; } }

public static class Toll
{
    public static decimal For(object vehicle) => vehicle switch
    {
        Car { Passengers: 0 } => 2.50m,
        Car _ => 2.00m,
        _ => throw new ArgumentException("Unknown vehicle")
    };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/switch-expression)

### Indices and ranges

`^1` means the last element, and `a..b` takes the elements from index `a` up to, but not including, `b`. It needs .NET Core 3.0 or later, or .NET Standard 2.1.

Before (C# 7.3):

```csharp
public static class OrderLog
{
    public static string Last(string[] ids) =>
        ids[ids.Length - 1];

    public static string[] AllButFirst(string[] ids)
    {
        var rest = new string[ids.Length - 1];
        Array.Copy(ids, 1, rest, 0, rest.Length);
        return rest;
    }
}
```

With C# 8:

```csharp
public static class OrderLog
{
    public static string Last(string[] ids) => ids[^1];

    public static string[] AllButFirst(string[] ids) => ids[1..];
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators#range-operator-)

### Default interface methods

An interface member can have a body. You can add a method to an interface that is already in use without breaking the classes that implement it. It needs .NET Core 3.0 or later, or .NET Standard 2.1; .NET Framework cannot run it. The cheat sheet rates it "Use with care". Before adding a default method, check runtime support and whether the fallback suits existing implementations.

Before (C# 7.3):

```csharp
public interface IOrder
{
    decimal Total { get; }
}

public static class OrderExtensions
{
    public static decimal TotalWithTax(
        this IOrder order, decimal rate) =>
        order.Total * (1 + rate);
}
```

With C# 8:

```csharp
public interface IOrder
{
    decimal Total { get; }

    decimal TotalWithTax(decimal rate) => Total * (1 + rate);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/interface#default-interface-members)

### Using declarations

Write `using var` and the object is disposed at the end of the enclosing scope, with no extra block or indentation.

Before (C# 7.3):

```csharp
using System.IO;

public static class Report
{
    public static void Save(string path, string text)
    {
        using (var writer = new StreamWriter(path))
        {
            writer.Write(text);
        }
    }
}
```

With C# 8:

```csharp
using System.IO;

public static class Report
{
    public static void Save(string path, string text)
    {
        using var writer = new StreamWriter(path);
        writer.Write(text);
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/using)

### Async streams

An `async` method can `yield return` items as an `IAsyncEnumerable<T>`. The caller reads them with `await foreach` while they arrive. It needs .NET Core 3.0 or later, or .NET Standard 2.1 (on older targets, add the Microsoft.Bcl.AsyncInterfaces package).

Before (C# 7.3):

```csharp
public class Order { public int Id { get; set; } }

public class OrderFeed
{
    public async Task<List<Order>> LoadAllAsync()
    {
        var all = new List<Order>();
        // the caller waits until every page is loaded
        for (int page = 1; page <= 3; page++)
            all.AddRange(await LoadPageAsync(page));
        return all;
    }

    private Task<List<Order>> LoadPageAsync(int page) =>
        Task.FromResult(new List<Order>());
}
```

With C# 8:

```csharp
public class Order { public int Id { get; set; } }

public class OrderFeed
{
    // read it with:
    // await foreach (var order in feed.StreamAllAsync())
    public async IAsyncEnumerable<Order> StreamAllAsync()
    {
        for (int page = 1; page <= 3; page++)
            foreach (var order in await LoadPageAsync(page))
                yield return order;
    }

    private Task<List<Order>> LoadPageAsync(int page) =>
        Task.FromResult(new List<Order>());
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/asynchronous-programming/generate-consume-asynchronous-stream)

## C# 9

C# 9 shipped with .NET 5 and is the default C# version for .NET 5.

### Top-level statements

Write the statements of a program directly in `Program.cs`, without a `Program` class or a `Main` method.

Before (C# 8):

```csharp
public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine($"Orders to ship: {args.Length}");
    }
}
```

With C# 9:

```csharp
Console.WriteLine($"Orders to ship: {args.Length}");
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements)

### Records

A `record` is a class made for data. The compiler writes value equality and `ToString` for you, and `with` makes a copy with some properties changed. It needs .NET 5 or later (on older targets, declare IsExternalInit yourself).

Before (C# 8):

```csharp
public class Customer : IEquatable<Customer>
{
    public Customer(string name, string email)
    {
        Name = name;
        Email = email;
    }

    public string Name { get; }
    public string Email { get; }

    public Customer WithName(string name) =>
        new Customer(name, Email);

    public bool Equals(Customer other) =>
        other != null
        && Name == other.Name
        && Email == other.Email;

    public override bool Equals(object obj) =>
        Equals(obj as Customer);

    public override int GetHashCode() =>
        HashCode.Combine(Name, Email);
}
```

With C# 9:

```csharp
public record Customer(string Name, string Email)
{
    public Customer WithName(string name) =>
        this with { Name = name };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record)

### Init-only setters

An `init` accessor lets callers set a property in an object initializer. After that, the value cannot change. It needs .NET 5 or later (on older targets, declare IsExternalInit yourself).

Before (C# 8):

```csharp
public class Order
{
    public Order(int id, string customer)
    {
        Id = id;
        Customer = customer;
    }

    public int Id { get; }
    public string Customer { get; }

    public static Order Sample() => new Order(42, "Ana");
}
```

With C# 9:

```csharp
public class Order
{
    public int Id { get; init; }
    public string Customer { get; init; }

    public static Order Sample() =>
        new Order { Id = 42, Customer = "Ana" };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/init)

### Relational and logical patterns

Patterns can compare with `<`, `>`, `<=` and `>=`, and combine with `and`, `or` and `not`. This also gives the null check `is not null`.

Before (C# 8):

```csharp
public static class Shipping
{
    public static decimal Fee(decimal total)
    {
        if (total < 0 || total > 10000)
            throw new ArgumentOutOfRangeException(nameof(total));
        if (total < 50) return 5.00m;
        if (total < 100) return 2.50m;
        return 0m;
    }
}
```

With C# 9:

```csharp
public static class Shipping
{
    public static decimal Fee(decimal total) => total switch
    {
        < 0 or > 10_000 =>
            throw new ArgumentOutOfRangeException(nameof(total)),
        < 50 => 5.00m,
        < 100 => 2.50m,
        _ => 0m
    };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/patterns#relational-patterns)

### Target-typed new

When the type is already clear from the left side, write `new()` without repeating the type name.

Before (C# 8):

```csharp
public class OrderBook
{
    private readonly Dictionary<string, decimal> _prices =
        new Dictionary<string, decimal>();
}
```

With C# 9:

```csharp
public class OrderBook
{
    private readonly Dictionary<string, decimal> _prices = new();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/new-operator#target-typed-new)

### Covariant return types

An override can return a more specific type than the method it overrides, so callers do not need a cast. It needs .NET 5 or later; older runtimes cannot run it. The cheat sheet rates it "Rarely needed". Override a factory or `Clone` method with a more specific return type so callers can skip the cast.

Before (C# 8):

```csharp
public class Order
{
    public virtual Order Clone() => new Order();
}

public class RushOrder : Order
{
    public override Order Clone() => new RushOrder();

    public static RushOrder Copy(RushOrder rush) =>
        (RushOrder)rush.Clone();
}
```

With C# 9:

```csharp
public class Order
{
    public virtual Order Clone() => new Order();
}

public class RushOrder : Order
{
    public override RushOrder Clone() => new RushOrder();

    public static RushOrder Copy(RushOrder rush) => rush.Clone();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/override)

## C# 10

C# 10 shipped with .NET 6 and is the default C# version for .NET 6.

### Global using directives

`global using` imports a namespace for every file in the project, so common usings are written once.

Before (C# 9):

```csharp
// OrderExporter.cs
using System.Text.Json;

public class OrderExporter
{
    public string Export(object order) =>
        JsonSerializer.Serialize(order);
}
```

With C# 10:

```csharp
// GlobalUsings.cs
global using System.Text.Json;

// OrderExporter.cs needs no using for JSON now
public class OrderExporter
{
    public string Export(object order) =>
        JsonSerializer.Serialize(order);
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/using-directive#the-global-modifier)

### File-scoped namespaces

End the namespace line with `;` and it applies to the whole file, which removes one level of indentation.

Before (C# 9):

```csharp
namespace Shop.Orders
{
    public class Order
    {
        public int Id { get; set; }
    }
}
```

With C# 10:

```csharp
namespace Shop.Orders;

public class Order
{
    public int Id { get; set; }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/namespace)

### Constant interpolated strings

A `const string` can be built with interpolation when every value inside the braces is also a constant string.

Before (C# 9):

```csharp
public static class Routes
{
    public const string Api = "/api";
    public const string Orders = Api + "/orders";
}
```

With C# 10:

```csharp
public static class Routes
{
    public const string Api = "/api";
    public const string Orders = $"{Api}/orders";
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/tokens/interpolated)

### Record structs

`record struct` gives a value type the same generated equality and `ToString` as a record class. Add `readonly` to make it immutable. It needs .NET 5 or later for a positional readonly record struct, which has init properties (on older targets, declare IsExternalInit yourself).

Before (C# 9):

```csharp
public readonly struct DeliveryPoint : IEquatable<DeliveryPoint>
{
    public DeliveryPoint(double latitude, double longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; }
    public double Longitude { get; }

    public bool Equals(DeliveryPoint other) =>
        Latitude == other.Latitude
        && Longitude == other.Longitude;

    public override bool Equals(object obj) =>
        obj is DeliveryPoint other && Equals(other);

    public override int GetHashCode() =>
        HashCode.Combine(Latitude, Longitude);
}
```

With C# 10:

```csharp
public readonly record struct DeliveryPoint(
    double Latitude, double Longitude);
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record)

### Extended property patterns

Reach a nested property in a pattern with a dot, as in `{ Address.City: "Belgrade" }`, instead of nesting braces.

Before (C# 9):

```csharp
public class Address { public string City { get; set; } }
public class Customer { public Address Address { get; set; } }

public static class Delivery
{
    public static bool IsLocal(Customer customer) =>
        customer is { Address: { City: "Belgrade" } };
}
```

With C# 10:

```csharp
public class Address { public string City { get; set; } }
public class Customer { public Address Address { get; set; } }

public static class Delivery
{
    public static bool IsLocal(Customer customer) =>
        customer is { Address.City: "Belgrade" };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/patterns#property-pattern)

### Parameterless struct constructors and field initializers

A struct can declare its own parameterless constructor and give fields and properties starting values. The cheat sheet rates it "Use with care". Keep the zero value valid because `default(T)` and new array elements skip the parameterless struct constructor.

Before (C# 9):

```csharp
public struct Money
{
    public Money(decimal amount, string currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }
    public string Currency { get; }

    public static Money Zero() => new Money(0, "EUR");
}
```

With C# 10:

```csharp
public struct Money
{
    public Money() { }
    public decimal Amount { get; init; } = 0;
    public string Currency { get; init; } = "EUR";

    public static Money Zero() => new Money();
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/struct#struct-initialization-and-default-values)

## C# 11

C# 11 shipped with .NET 7 and is the default C# version for .NET 7.

### Static abstract interface members

An interface can require static members, such as operators or factory methods. This is what makes generic math work, for example one `Sum<T>` for every number type. It needs .NET 7 or later; .NET Framework cannot run it. The cheat sheet rates it "Rarely needed". Reserve static abstract members for generic algorithms where each type supplies an operator or a method like `Parse`.

Before (C# 10):

```csharp
public static class Totals
{
    public static int Sum(int[] values)
    {
        int total = 0;
        foreach (var value in values) total += value;
        return total;
    }

    // and the same code again for decimal, double, long ...
    public static decimal Sum(decimal[] values)
    {
        decimal total = 0;
        foreach (var value in values) total += value;
        return total;
    }
}
```

With C# 11:

```csharp
using System.Numerics;

public static class Totals
{
    public static T Sum<T>(T[] values) where T : INumber<T>
    {
        T total = T.Zero;
        foreach (var value in values) total += value;
        return total;
    }
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/interface#static-abstract-and-virtual-members)

### List patterns

Match arrays and lists by their elements with patterns like `[first, .., last]`, where `..` matches any number of items. It needs .NET Core 3.0 or later, or .NET Standard 2.1.

Before (C# 10):

```csharp
public static class Cart
{
    public static string Summary(decimal[] prices)
    {
        if (prices.Length == 0) return "Empty cart";
        if (prices.Length == 1) return $"One item: {prices[0]}";
        return $"First {prices[0]}, last {prices[^1]}";
    }
}
```

With C# 11:

```csharp
public static class Cart
{
    public static string Summary(decimal[] prices) =>
        prices switch
        {
            [] => "Empty cart",
            [var only] => $"One item: {only}",
            [var first, .., var last] =>
                $"First {first}, last {last}"
        };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/patterns#list-patterns)

### Required members

Mark a property `required` and the compiler makes every object initializer set it. It needs .NET 7 or later (on older targets, declare RequiredMemberAttribute and CompilerFeatureRequiredAttribute yourself).

Before (C# 10):

```csharp
public class Customer
{
    public Customer(string email) { Email = email; }
    public string Email { get; init; }
    public string Name { get; init; }

    public static Customer Sample() =>
        new Customer("ana@example.com") { Name = "Ana" };
}
```

With C# 11:

```csharp
public class Customer
{
    public required string Email { get; init; }
    public string Name { get; init; }

    public static Customer Sample() =>
        new Customer { Email = "ana@example.com", Name = "Ana" };
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/required)

### Raw string literals

Text between `"""` quotes is taken exactly as written, so JSON, SQL or regex need no escaping. Add `$$` when the text itself has braces.

Before (C# 10):

```csharp
public static class Payloads
{
    public static string Order(int id) => $@"{{
    ""id"": {id},
    ""status"": ""new""
}}";
}
```

With C# 11:

```csharp
public static class Payloads
{
    public static string Order(int id) => $$"""
        {
            "id": {{id}},
            "status": "new"
        }
        """;
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/tokens/raw-string)

### UTF-8 string literals

Add the `u8` suffix to a string literal to get its UTF-8 bytes as a `ReadOnlySpan<byte>`, made at compile time. It needs .NET Core 2.1 or later, or .NET Standard 2.1 (on older targets, add the System.Memory package). The cheat sheet rates it "Rarely needed". Use `"GET"u8` when an API takes UTF-8 bytes directly and you want to avoid encoding a string at runtime.

Before (C# 10):

```csharp
public static class Http
{
    private static readonly byte[] ContentType =
        Encoding.UTF8.GetBytes("application/json");

    public static int ContentTypeLength() => ContentType.Length;
}
```

With C# 11:

```csharp
public static class Http
{
    private static ReadOnlySpan<byte> ContentType =>
        "application/json"u8;

    public static int ContentTypeLength() => ContentType.Length;
}
```

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/reference-types#utf-8-string-literals)

### Extended nameof scope

In an attribute on a method, `nameof` can name that method's parameters, so the attribute stays correct when a parameter is renamed.

Before (C# 10):

```csharp
using System.Diagnostics.CodeAnalysis;

public static class CustomerIds
{
    [return: NotNullIfNotNull("customerId")]
    public static string Normalize(string customerId) =>
        customerId?.Trim();
}
```

With C# 11:

```csharp
using System.Diagnostics.CodeAnalysis;

public static class CustomerIds
{
    [return: NotNullIfNotNull(nameof(customerId))]
    public static string Normalize(string customerId) =>
        customerId?.Trim();
}
```

The compiler does not enforce C# 11 for this example, so it also builds with C# 10.

[Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/nameof)
