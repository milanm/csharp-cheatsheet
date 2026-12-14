<div id="strings"></div>

# Strings

A `string` in C# is a sequence of Unicode characters, and `string` is another name for `System.String`. A string never changes after you create it, so every method that seems to change it returns a new string. This page covers string literals and the common string methods. [String formatting](#string-formatting) covers numbers and dates.

## String interpolation

An interpolated string starts with `$` and puts values inside `{ }` holes. A format string after a colon in the hole controls how the value looks.

```csharp
// Basic string creation
string greeting = "Hello";
string name = "World";
string message = greeting + " " + name; // "Hello World"

// String interpolation (C# 6.0+)
string interpolated = $"{greeting} {name}!"; // "Hello World!"
string padded = $"Order {7:D3}";              // "Order 007"
```

## Verbatim and raw string literals

A verbatim string (`@"..."`) ignores escape sequences, so it suits file paths. A raw string literal (`"""..."""`, C# 11+) keeps quotes and line breaks as they are, so it suits JSON and other text with many quotes.

```csharp
// Verbatim strings (preserves formatting and ignores
// escape sequences except "")
string path = @"C:\Users\UserName\Documents";
string multiline = @"This is a
multi-line string
that preserves formatting";

// Verbatim string interpolation
string verbatimInterpolated = $@"User {name}
Path: {path}";

// Raw string literals (C# 11+) - no escape sequences,
// preserves formatting
string json = """
{
    "name": "John Doe",
    "age": 30,
    "isActive": true
}
""";

// Raw string interpolation (C# 11+)
// The number of $ signs sets how many braces open
// an interpolation hole. With $$ a single { is literal
// JSON and {{ }} is the interpolation.
string userName = "Jane";
string rawInterpolated = $$"""
{
    "name": "{{userName}}",
    "created": "{{DateTime.Now}}"
}
""";
```

## UTF-8 literals and escape sequences

The `u8` suffix turns a string into its UTF-8 bytes at compile time. The `\e` escape sequence is the ESC character that terminals use for colors.

```csharp
// UTF-8 string literals (C# 11+) - ReadOnlySpan<byte>,
// no runtime encoding cost
ReadOnlySpan<byte> utf8 = "Hello"u8;

// Escape sequence for the ESC character (C# 13+),
// handy for terminal colors
string red = "\e[31mError\e[0m";
```

## Common string methods

A string never changes after you create it. Methods such as `Replace` and `Trim` return a new string and leave the original as it was.

```csharp
string text = "Hello, World!";
bool contains = text.Contains("World"); // true
string upper = text.ToUpper(); // "HELLO, WORLD!"
string lower = text.ToLower(); // "hello, world!"
string replaced = text.Replace("Hello", "Hi"); // "Hi, World!"
string trimmed = "  text  ".Trim(); // "text"
string[] split = text.Split(','); // ["Hello", " World!"]
int length = text.Length; // 13
```

## String comparison

Pass a `StringComparison` value when you compare strings, so the rule is clear to the reader. `Ordinal` compares the characters as they are, and `OrdinalIgnoreCase` ignores upper and lower case.

```csharp
bool equals = string.Equals(
    "abc", "ABC", StringComparison.OrdinalIgnoreCase); // true
int comparison = string.Compare(
    "abc", "ABC", StringComparison.Ordinal); // not equal
```

## StringBuilder

For better performance with repeated string concatenation (strings are immutable), use `StringBuilder`:

```csharp
using System.Text;

StringBuilder sb = new StringBuilder();
for (int i = 0; i < 100; i++)
{
    sb.Append($"Item {i}, ");
}
string result = sb.ToString();
```

**Additional resources:**

- [String class (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.string)
- [String interpolation (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/tokens/interpolated)
- [Raw String literals (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/tokens/raw-string)
- [String performance best practices](https://learn.microsoft.com/en-us/dotnet/standard/base-types/best-practices-strings)

