<div id="equality"></div>

# Equality

Equality in C# answers one of two questions. Are these the same object (reference equality)? Or do they hold the same values (value equality)? Which one `==` answers depends on the kind of type.

## == and Equals by kind of type

| Type | `==` compares | `Equals` compares |
|---|---|---|
| `class` | References, unless the class overloads `==` | References, unless the class overrides `Equals` |
| `struct` | Does not compile, unless the struct overloads `==` | All fields. It can use reflection, which is slow, so override it |
| `record` (class) | All properties | All properties |
| `record struct` | All properties | All properties |
| `string` | The text | The text |

```csharp
var a = new PersonClass("Ana");
var b = new PersonClass("Ana");
// Two different objects
Console.WriteLine(a == b);                 // False
Console.WriteLine(a.Equals(b));            // False

var r1 = new PersonRecord("Ana");
var r2 = new PersonRecord("Ana");
// Same values
Console.WriteLine(r1 == r2);               // True
// Still two objects
Console.WriteLine(ReferenceEquals(r1, r2)); // False

string s1 = "hi";
string s2 = new string(['h', 'i']);
object o1 = s1, o2 = s2;
// string compares the text
Console.WriteLine(s1 == s2);               // True
// == on object compares references
Console.WriteLine(o1 == o2);               // False
// Equals is virtual, so string's version runs
Console.WriteLine(o1.Equals(o2));          // True

public class PersonClass(string name)
{
    public string Name { get; } = name;
}
public record PersonRecord(string Name);
```

## Value equality in a class (`IEquatable<T>`)

To compare a class by its values, implement `IEquatable<T>` and override `Equals(object)` and `GetHashCode`. Override them together. Two equal objects must have the same hash code, or a `Dictionary` or a `HashSet` can't find them. A `record` writes all of this for you.

```csharp
var price = new Money(10m, "EUR");
var same = new Money(10m, "EUR");
Console.WriteLine(price == same);  // True
Console.WriteLine(new HashSet<Money> { price, same }.Count);  // 1

public sealed class Money : IEquatable<Money>
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency) =>
        (Amount, Currency) = (amount, currency);

    public bool Equals(Money? other) =>
        other is not null
        && Amount == other.Amount
        && Currency == other.Currency;

    public override bool Equals(object? obj) =>
        Equals(obj as Money);

    public override int GetHashCode() =>
        HashCode.Combine(Amount, Currency);

    public static bool operator ==(Money? left, Money? right) =>
        Equals(left, right);

    public static bool operator !=(Money? left, Money? right) =>
        !Equals(left, right);
}
```

## Collections, lists inside records, and strings

`==` on two lists compares references, so use `SequenceEqual` to compare the items. A record compares each property with its own `Equals`, so a list inside a record is still compared by reference. Strings have more than one correct comparison, so say which one you mean.

```csharp
List<int> x = [1, 2, 3];
List<int> y = [1, 2, 3];
Console.WriteLine(x == y);                 // False
Console.WriteLine(x.SequenceEqual(y));     // True

var o1 = new Order("1", ["apple"]);
var o2 = new Order("1", ["apple"]);
// The two lists are different objects
Console.WriteLine(o1 == o2);               // False

bool sameName = string.Equals(
    "Ana", "ANA", StringComparison.OrdinalIgnoreCase);  // True

public record Order(string Id, List<string> Items);
```

## class, struct, record or record struct?

| Use | When the type is |
|---|---|
| `class` | An object with an identity whose state changes over time, such as a customer, an order being edited or a service |
| `record` | Data you compare by value and don't change after you create it, such as a DTO, a message or an event |
| `readonly record struct` | A small value compared by value, such as a point, a money amount or an ID |
| `struct` | A small value type that you change in place for speed. Keep it small: Microsoft's guideline is under 16 bytes |

**Additional resources:**

- [Equality comparisons (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/statements-expressions-operators/equality-comparisons)
- [Value equality in records (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record#value-equality)
- [Choosing between class and struct (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/choosing-between-class-and-struct)
