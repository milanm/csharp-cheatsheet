<div id="string-formatting"></div>

# String formatting

A format string controls how a number or a date turns into text. The same format strings work in interpolated strings, in `string.Format` and in `ToString`. The outputs on this page come from .NET 11 with the `en-US` culture, unless a line says otherwise.

## Quick reference

| Task | Code | Output |
|---|---|---|
| Two decimal places | `$"{1234.5m:F2}"` | `1234.50` |
| Thousands separator and two decimals | `$"{1234.5m:N2}"` | `1,234.50` |
| Leading zeros | `$"{42:D5}"` | `00042` |
| Currency | `$"{1234.5m:C}"` | `$1,234.50` |
| Percent with one decimal | `$"{0.256:P1}"` | `25.6%` |
| Hexadecimal | `$"{255:X2}"` | `FF` |
| Date in ISO format | `$"{date:yyyy-MM-dd}"` | `2026-12-14` |
| Short date for the current culture | `$"{date:d}"` | `12/14/2026` |
| Time, 24-hour clock | `$"{date:HH:mm}"` | `09:05` |
| Date and time that a program reads back | `$"{date:O}"` | `2026-12-14T09:05:07.0000000` |
| Right-align in 6 characters | `$"[{42,6}]"` | `[    42]` |
| Left-align in 8 characters | `$"[{"Name",-8}]"` | `[Name    ]` |

## Interpolation and string.Format

Both give the same text. Interpolation is easier to read, and the compiler checks the names inside the holes. Use `string.Format` when the format string comes from somewhere else, such as a resource file with translations.

```csharp
decimal price = 1234.5m;
string product = "Book";

string a = $"{product} costs {price:C}";                      // "Book costs $1,234.50"
string b = string.Format("{0} costs {1:C}", product, price);  // Same text, holes by position
string c = price.ToString("C");                               // "$1,234.50", just the value
string d = string.Format("{0} and {1}, then {0} again", "A", "B");  // A position can repeat
```

## Standard numeric formats

A standard format is one letter, followed by a number that sets the precision. `D` pads a whole number with leading zeros, and it works only on integer types. `N` adds thousands separators and decimals, and it works on any number. Always give the precision, such as `N2`, because without it the number of decimals comes from the culture data. On .NET 11, `157.ToString("N")` gives `157.000` for `en-US`.

```csharp
int count = 157;
decimal amount = 1234.5m;

string d6 = count.ToString("D6");     // "000157"   D: integers only, pads with zeros
string n0 = count.ToString("N0");     // "157"      N0: no decimals
string n2 = amount.ToString("N2");    // "1,234.50" N2: separators and two decimals
string f2 = amount.ToString("F2");    // "1234.50"  F: no separators
string c = amount.ToString("C");      // "$1,234.50"
string p = 0.256.ToString("P1");      // "25.6%"    the value is multiplied by 100
string e = amount.ToString("E2");     // "1.23E+003"
string x = 255.ToString("X8");        // "000000FF"
// string bad = 12.5m.ToString("D");  // FormatException: D does not work on decimal
```

## Custom numeric formats

When no standard format fits, build one from symbols. `0` always shows a digit, `#` shows a digit only when there is one, and `;` separates the formats for positive numbers, negative numbers and zero.

```csharp
string fixedDigits = 3.1m.ToString("0.00");        // "3.10"
string optional = 3.1m.ToString("0.##");           // "3.1"
string grouped = 1234567.ToString("#,0");          // "1,234,567"
string percent = 0.256.ToString("0.0%");           // "25.6%"
string sign = 5.ToString("+0;-0;zero");            // "+5" (and "-5" or "zero")
```

## Date and time formats

Standard date formats such as `d` and `t` follow the culture, so the same code shows a different date in Germany. Custom formats such as `yyyy-MM-dd` give the same text everywhere. Note that `MM` is the month and `mm` is the minute.

```csharp
var date = new DateTime(2026, 12, 14, 9, 5, 7);

string shortDate = date.ToString("d");             // "12/14/2026"
string longDate = date.ToString("D");              // "Monday, December 14, 2026"
string shortTime = date.ToString("t");             // "9:05 AM", with a narrow no-break space before AM
string monthDay = date.ToString("M");              // "December 14"
string yearMonth = date.ToString("Y");             // "December 2026"
string sortable = date.ToString("s");              // "2026-12-14T09:05:07"
string roundTrip = date.ToString("O");             // "2026-12-14T09:05:07.0000000"
string iso = date.ToString("yyyy-MM-dd");          // "2026-12-14"
string custom = date.ToString("MMM d, yyyy HH:mm");  // "Dec 14, 2026 09:05"
```

## Alignment and padding

A number after a comma in the hole sets the width. A positive width aligns the text to the right and a negative width aligns it to the left. You can add a format after the width.

```csharp
Console.WriteLine($"[{"Name",-8}|{"Qty",5}]");     // "[Name    |  Qty]"
Console.WriteLine($"[{"Apple",-8}|{3,5}]");        // "[Apple   |    3]"
Console.WriteLine($"[{1234.5m,12:N2}]");           // "[    1,234.50]"

string padded = "42".PadLeft(5, '0');               // "00042"
```

## Culture

Formatting uses the current culture of the thread by default. Use the reader's culture for text that people read. Use `CultureInfo.InvariantCulture` for text that a program reads back, such as files, logs, CSV and JSON, so the output does not change from one machine to another.

```csharp
using System.Globalization;

decimal amount = 1234.5m;
var us = CultureInfo.GetCultureInfo("en-US");
var de = CultureInfo.GetCultureInfo("de-DE");

string inUs = amount.ToString("N2", us);                      // "1,234.50"
string inGermany = amount.ToString("N2", de);                 // "1.234,50"
string euros = amount.ToString("C", de);                      // "1.234,50 €"
string germanDate = new DateTime(2026, 12, 14).ToString("d", de);  // "14.12.2026"

string invariant = amount.ToString("N2", CultureInfo.InvariantCulture);       // "1,234.50" everywhere
string fromHoles = string.Create(CultureInfo.InvariantCulture, $"{amount:N2}"); // Interpolation, .NET 6+
string older = FormattableString.Invariant($"{amount:N2}");                     // Same, older API
```

## Braces in a format string

Double a brace to show it as text. In raw string literals, use more `$` signs instead, as shown in [Strings](#verbatim-and-raw-string-literals).

```csharp
int id = 42;
string json = $"{{ \"id\": {id} }}";               // "{ "id": 42 }"
string same = string.Format("{{ \"id\": {0} }}", id);
```

**Additional resources:**

- [Standard numeric format strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-numeric-format-strings)
- [Custom numeric format strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-numeric-format-strings)
- [Standard date and time format strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/standard-date-and-time-format-strings)
- [Custom date and time format strings (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/custom-date-and-time-format-strings)
- [Composite formatting (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/base-types/composite-formatting)
