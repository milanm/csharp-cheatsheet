<div id="conversions"></div>

# Conversions

C# converts between types in a few ways. An implicit conversion is always safe, so the compiler does it for you. Everything else needs a cast, a parse method or the `Convert` class, and it can lose data or fail.

| Conversion | What happens |
|---|---|
| [Implicit](#implicit-and-explicit-conversions) | `long big = small` needs no cast, because no data is lost |
| [Explicit cast](#implicit-and-explicit-conversions) | `(int)9.99` is `9`. A cast can lose data |
| [Parse](#parsing-strings) | `int.Parse` throws if the text is not valid |
| [TryParse](#parsing-strings) | `int.TryParse` returns `false` instead of throwing |
| [Convert class](#the-convert-class) | `Convert.ToInt32(2.5)` is `2`: it rounds to the even number |
| [Rounding](#rounding-numbers) | `Math.Round(2.5)` is also `2` by default |
| [double to decimal](#from-double-to-decimal-net-11) | `(decimal)1.23` is not exactly `1.23` on .NET 11+. Write `1.23m` |
| [Reference cast](#cast-as-and-is-for-reference-types) | `(string)value` throws `InvalidCastException` if the type is wrong |
| [as](#cast-as-and-is-for-reference-types) | `value as string` returns `null` if the type is wrong |
| [is](#cast-as-and-is-for-reference-types) | `value is string s` tests the type and gives you `s` |
| [Your own conversions](#your-own-conversions) | `implicit operator` and `explicit operator` on your own type |

## Implicit and explicit conversions

A conversion that can't lose data is implicit, such as `int` to `long`. A conversion that can lose data needs a cast. A cast from `double` to `int` drops the decimal part, and a cast to a smaller integer type keeps only the bits that fit.

```csharp
int small = 42;
long big = small;         // Implicit: every int fits in a long
double asDouble = small;  // Implicit

double price = 9.99;
// The cast drops the decimal part, it does not round
int whole = (int)price;     // 9
int negative = (int)-9.99;  // -9

long huge = long.MaxValue;
// Only the low 32 bits are kept
int cut = (int)huge;  // -1
// Throws OverflowException instead
int safe = checked((int)huge);
```

## Parsing strings

`Parse` throws an exception when the text is not a valid number or date. `TryParse` returns `false` instead, so use it for input from users, files and the network. Both use the current culture unless you pass one.

```csharp
using System.Globalization;

int count = int.Parse("123");  // Throws FormatException for "abc"

if (int.TryParse("abc", out int value))  // false, value is 0
{
    Console.WriteLine(value);
}

decimal price =
    decimal.Parse("19.99", CultureInfo.InvariantCulture);
// 15: the comma is a thousands separator
decimal usNumber =
    decimal.Parse("1,5", CultureInfo.GetCultureInfo("en-US"));
// 1.5
decimal deNumber =
    decimal.Parse("1,5", CultureInfo.GetCultureInfo("de-DE"));

DateTime date =
    DateTime.Parse("2026-12-14", CultureInfo.InvariantCulture);
// Exact format
bool ok = DateOnly.TryParseExact(
    "14.12.2026", "dd.MM.yyyy", out DateOnly day);

DayOfWeek friday = Enum.Parse<DayOfWeek>("Friday");
bool found = Enum.TryParse(
    "friday", ignoreCase: true, out DayOfWeek parsed);
```

## The Convert class

`Convert` converts between the built-in types. It rounds numbers to the nearest whole number, and when a number is exactly in the middle, it rounds to the even one. It also reads and writes numbers in other bases.

```csharp
int fromText = Convert.ToInt32("42");
// 0, where int.Parse(null) throws
int fromNull = Convert.ToInt32((string?)null);
int down = Convert.ToInt32(2.5);  // 2: rounds to the even number
int up = Convert.ToInt32(3.5);    // 4
// true, case does not matter
bool flag = Convert.ToBoolean("True");

string binary = Convert.ToString(10, 2);      // "1010"
int fromHex = Convert.ToInt32("FF", 16);      // 255
string hex = Convert.ToHexString([255, 16]);  // "FF10" (.NET 5+)
// The bytes of "Hi"
byte[] bytes = Convert.FromBase64String("SGk=");
```

## Rounding numbers

`Math.Round` also rounds a middle value to the even number by default, which surprises many people. Pass `MidpointRounding.AwayFromZero` to get the rounding taught in school.

```csharp
double a = Math.Round(2.5);                                // 2
double b = Math.Round(2.5, MidpointRounding.AwayFromZero); // 3
double c = Math.Round(2.345, 2);                           // 2.35
double floor = Math.Floor(-2.5);                           // -3
double ceiling = Math.Ceiling(2.1);                        // 3
double truncate = Math.Truncate(-2.7);                     // -2
```

## From double to decimal (.NET 11+)

A `double` can't store most decimal fractions exactly, so the `double` value `1.23` is a little less than 1.23. Since .NET 11, a cast from `double` to `decimal` keeps as many of its digits as a `decimal` can hold. Earlier versions kept only 15 significant digits, so the same cast gave `1.23`. When you mean an exact decimal number, write a `decimal` literal with the `m` suffix.

```csharp
decimal fromDouble = (decimal)1.23;
// .NET 11: 1.2299999999999999822364316060
// .NET 10 and earlier: 1.23

decimal exact = 1.23m;  // 1.23
```

This also changes test results. In xUnit, `[InlineData(0.1)]` passes a `double` to a `decimal` parameter, so on .NET 11 the test gets `0.1000000000000000055511151231`. Pass the value as a string and parse it, or use `[MemberData]` with real `decimal` values.

## Cast, as and is for reference types

For reference types, a cast throws `InvalidCastException` when the object is of another type. `as` returns `null` instead, and `is` tests the type and gives you a typed variable in one step.

```csharp
object value = "text";

// Throws InvalidCastException if value is not a string
string s1 = (string)value;
string? s2 = value as string;  // null if value is not a string

if (value is string s3)        // Test and convert in one step
{
    Console.WriteLine(s3.Length);
}
```

## Your own conversions

A type can define its own conversions with `implicit operator` and `explicit operator`. Make a conversion implicit only when it can never fail or lose data.

```csharp
Meters distance = (Meters)5.0;
double raw = distance;              // 5

public readonly record struct Meters(double Value)
{
    // Always safe
    public static implicit operator double(Meters m) => m.Value;
    // The caller has to say so
    public static explicit operator Meters(double v) => new(v);
}
```

**Additional resources:**

- [Casting and type conversions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/types/casting-and-type-conversions)
- [Parsing numeric strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/parsing-numeric)
- [Convert class (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.convert)
- [User-defined conversion operators (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/user-defined-conversion-operators)
