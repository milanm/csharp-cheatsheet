# Modern C# examples

Before and after code for every feature in [SKILL.md](SKILL.md), oldest version first. Every "With C# N" example compiles with C# N and, where the compiler enforces the version, fails with the version before it. Generated from data/csharp-features.json; do not edit by hand.

## C# 6

### String interpolation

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

### Null-conditional operators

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

### Auto-property initializers and read-only auto-properties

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

### Expression-bodied members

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

### Index initializers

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

### Using static directive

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

### The nameof operator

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

## C# 7

### Tuples

It needs .NET Framework 4.7 or later, .NET Core 2.0 or later, or .NET Standard 2.0 (older targets: the System.ValueTuple package).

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

### Type patterns with is and switch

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

### Local functions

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

### Out variables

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

### Ref returns and ref locals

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

### Throw expressions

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

### Binary literals and digit separators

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

## C# 7.1

### Async Main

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

### Default literal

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

## C# 7.2

### Private protected access modifier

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

### Span\<T\> and ref struct

It needs .NET Core 2.1 or later, or .NET Standard 2.1 (older targets: the System.Memory package).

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

## C# 7.3

### Enum, Delegate and unmanaged constraints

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

## C# 8

### Nullable reference types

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

### Null-coalescing assignment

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

### Switch expressions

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

### Indices and ranges

It needs .NET Core 3.0 or later, or .NET Standard 2.1.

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

### Default interface methods

It needs .NET Core 3.0 or later, or .NET Standard 2.1; .NET Framework cannot run it.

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

### Using declarations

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

### Async streams

It needs .NET Core 3.0 or later, or .NET Standard 2.1 (older targets: the Microsoft.Bcl.AsyncInterfaces package).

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

## C# 9

### Top-level statements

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

### Records

It needs .NET 5 or later (older targets: declare IsExternalInit yourself).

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

### Init-only setters

It needs .NET 5 or later (older targets: declare IsExternalInit yourself).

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

### Relational and logical patterns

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

### Target-typed new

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

### Covariant return types

It needs .NET 5 or later; older runtimes cannot run it.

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

## C# 10

### Global using directives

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

### File-scoped namespaces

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

### Constant interpolated strings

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

### Record structs

It needs .NET 5 or later for a positional readonly record struct, which has init properties (older targets: declare IsExternalInit yourself).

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

### Extended property patterns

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

### Parameterless struct constructors and field initializers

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

## C# 11

### Static abstract interface members

It needs .NET 7 or later; .NET Framework cannot run it.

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

### List patterns

It needs .NET Core 3.0 or later, or .NET Standard 2.1.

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

### Required members

It needs .NET 7 or later (older targets: declare RequiredMemberAttribute and CompilerFeatureRequiredAttribute yourself).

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

### Raw string literals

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

### UTF-8 string literals

It needs .NET Core 2.1 or later, or .NET Standard 2.1 (older targets: the System.Memory package).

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

### Extended nameof scope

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

## C# 12

### Collection expressions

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

### Primary constructors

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

### Alias any type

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

### Default lambda parameters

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

### Inline arrays

It needs .NET 8 or later; older runtimes cannot run it.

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

## C# 13

### Params collections

It needs .NET Core 2.1 or later, or .NET Standard 2.1, for a span parameter (older targets: the System.Memory package); other collection types work on any target.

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

### New lock object

It needs .NET 9 or later.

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

### Partial properties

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

### Method group natural type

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

### The \e escape sequence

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

### Ref structs as type arguments

It needs .NET 9 or later; older runtimes cannot run it.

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

## C# 14

### Extension members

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

### The field keyword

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

### Null-conditional assignment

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

### Modifiers on simple lambda parameters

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

### Partial constructors and events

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

### Implicit span conversions

It needs .NET Core 2.1 or later, or .NET Standard 2.1 (older targets: the System.Memory package).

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

## C# 15

### Union types

It needs .NET 11 or later.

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

### Closed hierarchies

It needs .NET 11 or later.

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

### Collection expression arguments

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

### Extension indexers

Before (C# 14):

```csharp
using System.Text.Json;

public static class Orders
{
    public static string CustomerName(JsonElement order) =>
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
    public static string CustomerName(JsonElement order) =>
        order["customer"]["name"].GetString();
}
```

### Labeled break and continue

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
