<div id="operators"></div>

# Operators

C# has the arithmetic, comparison and logical operators you know from other C-style languages. This page covers the operators that are specific to C# or that came with newer versions. Each heading names the operator in words, so you can find it by name or by symbol.

| Operator | Name | What it does |
|---|---|---|
| `?.` `?[]` | [Null-conditional](#null-conditional-operator--and-) | Reads a member or an element only when the value is not null |
| `??` `??=` | [Null-coalescing](#null-coalescing-operators--and-) | Uses the right value when the left one is null |
| `!` | [Null-forgiving](#null-forgiving-operator-) | Stops a nullable warning. Does nothing at run time |
| `?:` | [Conditional](#conditional-operator-) | Picks one of two values |
| `=>` | [Lambda](#lambda-operator-) | Separates the parameters of a lambda from its body |
| `^` `..` | [Index and range](#index-and-range-operators--and-) | `^1` is the last element. `a..b` takes a slice |
| `is` `as` `typeof` | [Type-testing](#type-testing-operators-is-as-typeof) | Tests a type, converts to it, or gets its `Type` |
| `with` | [with expression](#the-with-expression) | Copies a record or a struct with some properties changed |
| `nameof` `sizeof` `default` | [nameof, sizeof and default](#nameof-sizeof-and-default) | Gives a name, a size in bytes or a default value |
| `checked` `unchecked` | [checked and unchecked](#checked-and-unchecked) | Throws on integer overflow, or lets it wrap around |
| `&` `\|` `^` `~` `>>>` | [Bitwise and shift](#bitwise-and-shift-operators) | Work on bits. `>>>` shifts right and fills with zeros (C# 11+) |

## Null-conditional operator (?. and ?[])

`?.` and `?[]` access a member or an element only when the value on the left is not null. If it is null, the whole expression is null and nothing else runs.

```csharp
Customer? customer = FindCustomer(42);

// null if customer or Address is null
string? city = customer?.Address?.City;
// int? because the result can be null
int? count = customer?.Orders?.Count;
Order? firstOrder = customer?.Orders?[0];  // ?[] for indexers

// The call runs only if both are not null
customer?.Orders?.Clear();
// Call a delegate only when it is set
onSaved?.Invoke(customer);

// Null-conditional assignment (C# 14+): the right side
// runs only if customer is not null
customer?.Name = "Alice";
customer?.Points += 10;
```

## Null-coalescing operators (?? and ??=)

`??` returns the left value if it is not null, and the right value otherwise. `??=` assigns the right value only when the variable is null.

```csharp
string name = input ?? "Anonymous";        // Fallback value
int length = customer?.Name?.Length ?? 0;  // Common pair with ?.
string id = settings.Id
    ?? throw new InvalidOperationException("No id");

List<string>? cache = null;
cache ??= [];  // Creates the list only once
cache.Add("item");
```

## Null-forgiving operator (!)

A `!` after an expression tells the compiler that the value is not null, so it stops the nullable warning. It changes nothing at run time. If you are wrong, you still get a `NullReferenceException`.

```csharp
string? fromConfig = Environment.GetEnvironmentVariable("HOME");
// No warning, but throws if the variable is not set
int length = fromConfig!.Length;
```

## Conditional operator (?:)

The conditional operator picks one of two values. Use it for short choices and an `if` statement for anything longer.

```csharp
int age = 20;
string group = age >= 18 ? "Adult" : "Minor";

int a = 1, b = 2;
// Conditional ref picks a variable (C# 7.2+)
ref int bigger = ref (a > b ? ref a : ref b);
bigger = 10;  // b is now 10
```

## Lambda operator (=>)

`=>` separates the parameters of a lambda from its body. The same symbol also gives a method, property or constructor an expression body.

```csharp
Func<int, int> square = x => x * x;
Func<int, int, int> add = (x, y) => x + y;

public class Order(int id, decimal total)
{
    // Expression-bodied property
    public decimal TotalWithTax => total * 1.2m;
    // Expression-bodied method
    public override string ToString() => $"Order {id}";
}
```

## Index and range operators (^ and ..)

`^n` counts from the end, so `^1` is the last element. `a..b` takes the elements from index `a` up to, but not including, `b`. Both work on arrays, strings, spans and `List<T>`.

```csharp
int[] numbers = [10, 20, 30, 40, 50];

int last = numbers[^1];           // 50
int[] middle = numbers[1..4];     // [20, 30, 40]
int[] firstTwo = numbers[..2];    // [10, 20]
int[] lastTwo = numbers[^2..];    // [40, 50]
string word = "Hello"[1..^1];     // "ell"

Range r = 1..^1;                  // Index and Range are types too
Index i = ^2;
```

## Type-testing operators (is, as, typeof)

`is` checks a type and can declare a variable in one step. `as` converts to a reference or nullable type and returns null when the conversion fails. `typeof` gives the `Type` object of a type.

```csharp
object value = "text";

if (value is string s)  // Type test and a new variable
    Console.WriteLine(s.Length);

string? text = value as string;  // null instead of an exception
// System.Collections.Generic.List`1[System.Int32]
Type type = typeof(List<int>);
bool isString = value.GetType() == typeof(string);
```

The [Pattern matching](#pattern-matching) section shows what `is` can do with patterns.

## The with expression

`with` makes a copy of a record, a struct or an anonymous type and changes the properties you list. The original stays as it was. The copy is shallow, so a list inside it is shared.

```csharp
var alice = new Person("Alice", 30);
// New Person("Alice", 31); alice is unchanged
var older = alice with { Age = 31 };

public record Person(string Name, int Age);
```

## nameof, sizeof and default

`nameof` gives the name of a variable, type or member as a string, checked by the compiler. `sizeof` gives the size of an unmanaged type in bytes. `default` gives the default value of a type: 0, false or null.

```csharp
void Rename(string newName)
{
    ArgumentException.ThrowIfNullOrEmpty(
        newName, nameof(newName));  // "newName"
}

int bytes = sizeof(long);             // 8
int zero = default;                   // 0
string? nothing = default;            // null
// Unbound generic (C# 14+)
string listName = nameof(List<>);     // "List"
```

## checked and unchecked

Integer arithmetic does not check for overflow by default, so a value that grows too big wraps around. Inside `checked`, an overflow throws an `OverflowException`.

```csharp
int max = int.MaxValue;
int wrapped = max + 1;  // -2147483648, wraps around by default

try
{
    int boom = checked(max + 1);      // Throws OverflowException
}
catch (OverflowException)
{
    Console.WriteLine("Too big for an int");
}

// A constant overflow does not compile without unchecked
int constant = unchecked(int.MaxValue + 1);
```

## Bitwise and shift operators

`&`, `|`, `^` and `~` work on the bits of integers and on `[Flags]` enums. `>>>` (C# 11+) shifts right without keeping the sign bit.

```csharp
Access rights = Access.Read | Access.Write;     // Combine flags
bool canWrite = (rights & Access.Write) != 0;   // Test a flag
bool canRead = rights.HasFlag(Access.Read);
rights &= ~Access.Write;                        // Remove a flag

int negative = -16;
// Keeps the sign
int signed = negative >> 2;     // -4
// Fills with zeros (C# 11+)
int unsigned = negative >>> 2;  // 1073741820

[Flags]
public enum Access { None = 0, Read = 1, Write = 2, Execute = 4 }
```

## Operator overloading

Your own types can define operators such as `+`, `==` or `<`. [Operator overloading](#operator-overloading-1) shows how. C# 14 also adds compound assignment operators such as `+=` that change the object in place.

**Additional resources:**

- [C# operators and expressions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/)
- [Member access operators, including ?. and ^ (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators)
- [?? and ??= operators (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/null-coalescing-operator)
- [Type-testing operators (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/type-testing-and-cast)
