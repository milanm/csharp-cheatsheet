<div id="basic-types-and-literals"></div>

# Basic types and literals

C# is a strongly-typed language with a comprehensive type system that forms the foundation of all C# programs. Understanding these basic types is essential for writing efficient and type-safe code. 

C# types are categorized as **value types** (the variable holds the data itself and copies on assignment) and **reference types** (the variable holds a reference to an object on the managed heap). Value types often live on the stack or inline in another object, but that is an implementation detail, not part of the language definition.

## Numeric types

Use `int` for whole numbers, `double` for measurements and `decimal` for money, where small rounding errors are not acceptable. A suffix on the literal sets its type: `L` for `long`, `f` for `float` and `m` for `decimal`.

```csharp
// Integer types
byte byteValue = 255;                // 8-bit unsigned integer (0 to 255)
sbyte sbyteValue = -128;             // 8-bit signed integer (-128 to 127)
short shortValue = -32768;           // 16-bit signed integer (-32,768 to 32,767)
ushort ushortValue = 65535;          // 16-bit unsigned integer (0 to 65,535)
int intValue = -2147483648;          // 32-bit signed integer (-2,147,483,648 to 2,147,483,647)
uint uintValue = 4294967295;         // 32-bit unsigned integer (0 to 4,294,967,295)
long longValue = -9223372036854775808; // 64-bit signed integer (-9,223,372,036,854,775,808 to 9,223,372,036,854,775,807)
ulong ulongValue = 18446744073709551615; // 64-bit unsigned integer (0 to 18,446,744,073,709,551,615)

// Integer literals
int decimalLiteral = 42;             // Decimal (base 10)
int hexLiteral = 0x2A;               // Hexadecimal (base 16)
int binaryLiteral = 0b101010;        // Binary (base 2)
int withSeparator = 1_000_000;       // Digit separator for readability

// Floating point types
float floatValue = 3.14f;            // 32-bit floating-point (7 significant digits precision)
double doubleValue = 3.14159265359;  // 64-bit floating-point (15-16 significant digits precision)
decimal decimalValue = 3.14159265359m; // 128-bit high-precision decimal (28-29 significant digits)
```

## Booleans, characters, dates and times

`DateTime` holds a date and a time. Since .NET 6, `DateOnly` and `TimeOnly` hold just one of the two, and `TimeSpan` is a length of time.

```csharp
// Boolean type
bool trueValue = true;
bool falseValue = false;

// Character type
char charValue = 'A';                // Unicode character
char unicodeChar = '\u0041';         // Unicode escape sequence for 'A'
char escapeChar = '\n';              // Newline escape sequence

// DateTime and TimeSpan
DateTime now = DateTime.Now;
DateTime utcNow = DateTime.UtcNow;
DateOnly today = DateOnly.FromDateTime(DateTime.Today); // Date without time (.NET 6+)
TimeOnly noon = new TimeOnly(12, 0, 0);                 // Time without date (.NET 6+)
DateTime specific = new DateTime(2023, 1, 1);
TimeSpan oneHour = TimeSpan.FromHours(1);
TimeSpan duration = TimeSpan.FromMinutes(90);
```

## Nullable types and default values

A `?` after a value type lets it hold `null`. The `default` keyword gives the default value of a type, which is 0, `false` or `null`.

```csharp
// Nullable types (can be null)
int? nullableInt = null;
bool? nullableBool = null;

// Default values
int defaultInt = default;            // 0
bool defaultBool = default;          // false
string defaultString = default;      // null
DateTime defaultDateTime = default;  // 0001-01-01 00:00:00
```

## Type aliases and nameof

A `using` alias gives a short name to any type, including tuples. It goes at the top of the file, with the other `using` directives.

```csharp
// Alias any type, including tuples and nullable types (C# 12+, at file top)
using intptr = nint;               // Native-sized integer
using uintptr = nuint;             // Unsigned native-sized integer
using Point = (int X, int Y);      // Tuple alias

// nameof with unbound generic types (C# 14+)
string listName = nameof(List<>);            // "List"
string dictName = nameof(Dictionary<,>);     // "Dictionary"
```

## Type inference with var

With `var`, the compiler works out the type from the value on the right. The type is still fixed at compile time.

```csharp
var inferredInt = 42;                // Compiler infers int
var inferredString = "Hello";        // Compiler infers string
var inferredList = new List<int>();  // Compiler infers List<int>
```

## Constants, readonly, init and required

A `const` value is fixed at compile time. A `readonly` field gets its value once, at run time, in its declaration or in a constructor.

```csharp
// Compile-time constants (must be primitive types or string)
const double Pi = 3.14159;
const string AppName = "MyApp";

// Runtime constants
readonly DateTime StartTime = DateTime.Now;

// Static readonly - initialized only once at runtime
public static readonly HttpClient SharedClient = new HttpClient();

// Init-only setter - can only be set during initialization
public string Id { get; init; } = Guid.NewGuid().ToString();

// Required member (C# 11+) - callers must set it in an object initializer
public required string Name { get; init; }
```

**Additional resources:**

- [Built-in types (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/built-in-types)
- [Value types (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/value-types)
- [Reference types (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/reference-types)
- [Constants (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/const)
- [DateOnly and timeOnly types (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-6#dateonly-and-timeonly)

