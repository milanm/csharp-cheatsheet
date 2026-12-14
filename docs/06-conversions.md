<div id="conversions"></div>

# Conversions

C# converts between types in a few ways. An implicit conversion is always safe, so the compiler does it for you. Everything else needs a cast, a parse method or the `Convert` class, and it can lose data or fail.

## Implicit and explicit conversions

A conversion that can't lose data is implicit, such as `int` to `long`. A conversion that can lose data needs a cast. A cast from `double` to `int` drops the decimal part, and a cast to a smaller integer type keeps only the bits that fit.

```csharp
int small = 42;
long big = small;                  // Implicit: every int fits in a long
double asDouble = small;           // Implicit

double price = 9.99;
int whole = (int)price;            // 9: the cast drops the decimal part, it does not round
int negative = (int)-9.99;         // -9

long huge = long.MaxValue;
int cut = (int)huge;               // -1: only the low 32 bits are kept
int safe = checked((int)huge);     // Throws OverflowException instead
```

## Parsing strings

`Parse` throws an exception when the text is not a valid number or date. `TryParse` returns `false` instead, so use it for input from users, files and the network. Both use the current culture unless you pass one.

```csharp
using System.Globalization;

int count = int.Parse("123");                          // Throws FormatException for "abc"

if (int.TryParse("abc", out int value))                // false, value is 0
{
    Console.WriteLine(value);
}

decimal price = decimal.Parse("19.99", CultureInfo.InvariantCulture);
decimal usNumber = decimal.Parse("1,5", CultureInfo.GetCultureInfo("en-US"));   // 15: the comma is a thousands separator
decimal deNumber = decimal.Parse("1,5", CultureInfo.GetCultureInfo("de-DE"));   // 1.5

DateTime date = DateTime.Parse("2026-12-14", CultureInfo.InvariantCulture);
bool ok = DateOnly.TryParseExact("14.12.2026", "dd.MM.yyyy", out DateOnly day);  // Exact format

DayOfWeek friday = Enum.Parse<DayOfWeek>("Friday");
bool found = Enum.TryParse("friday", ignoreCase: true, out DayOfWeek parsed);
```

## The Convert class

`Convert` converts between the built-in types. It rounds numbers to the nearest whole number, and when a number is exactly in the middle, it rounds to the even one. It also reads and writes numbers in other bases.

```csharp
int fromText = Convert.ToInt32("42");
int fromNull = Convert.ToInt32((string?)null);   // 0, where int.Parse(null) throws
int down = Convert.ToInt32(2.5);                 // 2: rounds to the even number
int up = Convert.ToInt32(3.5);                   // 4
bool flag = Convert.ToBoolean("True");           // true, case does not matter

string binary = Convert.ToString(10, 2);         // "1010"
int fromHex = Convert.ToInt32("FF", 16);         // 255
string hex = Convert.ToHexString([255, 16]);     // "FF10" (.NET 5+)
byte[] bytes = Convert.FromBase64String("SGk="); // The bytes of "Hi"
```

## Rounding numbers

`Math.Round` also rounds a middle value to the even number by default, which surprises many people. Pass `MidpointRounding.AwayFromZero` to get the rounding taught in school.

```csharp
double a = Math.Round(2.5);                                  // 2
double b = Math.Round(2.5, MidpointRounding.AwayFromZero);   // 3
double c = Math.Round(2.345, 2);                             // 2.35
double floor = Math.Floor(-2.5);                             // -3
double ceiling = Math.Ceiling(2.1);                          // 3
double truncate = Math.Truncate(-2.7);                       // -2
```

## Cast, as and is for reference types

For reference types, a cast throws `InvalidCastException` when the object is of another type. `as` returns `null` instead, and `is` tests the type and gives you a typed variable in one step.

```csharp
object value = "text";

string s1 = (string)value;          // Throws InvalidCastException if value is not a string
string? s2 = value as string;       // null if value is not a string

if (value is string s3)             // Test and convert in one step
{
    Console.WriteLine(s3.Length);
}
```

## Your own conversions

A type can define its own conversions with `implicit operator` and `explicit operator`. Make a conversion implicit only when it can never fail or lose data.

```csharp
public readonly record struct Meters(double Value)
{
    public static implicit operator double(Meters m) => m.Value;   // Always safe
    public static explicit operator Meters(double v) => new(v);    // The caller has to say so
}

Meters distance = (Meters)5.0;
double raw = distance;              // 5
```

**Additional resources:**

- [Casting and type conversions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/types/casting-and-type-conversions)
- [Parsing numeric strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/parsing-numeric)
- [Convert class (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.convert)
- [User-defined conversion operators (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/user-defined-conversion-operators)
