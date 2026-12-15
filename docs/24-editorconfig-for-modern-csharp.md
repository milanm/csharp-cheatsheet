<div id="editorconfig-for-modern-csharp"></div>

# Enforce modern C# with .editorconfig

Coding agents write C# the way most code in their training data is written, and much of that code is several versions old. The .NET SDK has code-style rules that check the C# version of your project. A rule asks for a newer form only when your C# version has it. Turn these rules on in the build, and `dotnet build` fails on the old forms. A person or an agent then has to fix them before the code is merged. This page gives you two project settings and a ready `.editorconfig` file. The results on this page come from real builds with the .NET 11 SDK, on .NET 11 with C# 15, on .NET 8 with C# 12, and with C# 10.

| Rule | What it asks for |
|---|---|
| [`IDE0161`](#files-and-namespaces) | `namespace App;` for the whole file (C# 10+) |
| [`IDE0210`](#files-and-namespaces) | Top-level statements instead of `Main` (C# 9+) |
| [`IDE0063`](#files-and-namespaces) | `using var` with no braces (C# 8+) |
| [`IDE0041` `IDE0150`](#null-checks) | `is null` and `is not null` |
| [`IDE0031` `IDE1005`](#null-checks) | `?.` and `handler?.Invoke()` |
| [`IDE0029` `IDE0030` `IDE0270` `IDE0016`](#null-checks) | `??` and `?? throw` |
| [`IDE0074`](#null-checks) | `??=` (C# 8+) |
| [`CA1510` to `CA1513`](#null-checks) | `ArgumentNullException.ThrowIfNull` and the other throw helpers (.NET 6+, all four from .NET 8) |
| [`IDE0019` `IDE0020` `IDE0260`](#pattern-matching-rules) | `is Circle c` instead of `as` or a cast |
| [`IDE0066`](#pattern-matching-rules) | A `switch` expression (C# 8+) |
| [`IDE0078` `IDE0083`](#pattern-matching-rules) | `is >= '0' and <= '9'` and `is not` (C# 9+) |
| [`IDE0170`](#pattern-matching-rules) | `{ Start.X: 0 }` (C# 10+) |
| [`IDE0090`](#objects-and-collections) | Target-typed `new()` (C# 9+) |
| [`IDE0028` `IDE0300` to `IDE0306`](#objects-and-collections) | Collection expressions such as `[1, 2, 3]` (C# 12+) |
| [`IDE0032` `IDE0360`](#objects-and-collections) | Auto-properties, and the `field` keyword on C# 14+ |
| [`IDE0056` `IDE0057`](#smaller-forms) | `s[^1]` and `s[..^1]` (C# 8+) |
| [`IDE0018` `IDE0034` `IDE0180`](#smaller-forms) | `out var`, `default` and a swap with a tuple |
| [`IDE0071` `IDE0082` `IDE0280`](#smaller-forms) | `{count}` with no `ToString()`, and `nameof` |
| [`IDE0200`](#smaller-forms) | A method group instead of `x => M(x)` (C# 11+) |
| [`IDE0330`](#smaller-forms) | `System.Threading.Lock` on .NET 9 or later (C# 13+) |
| [`IDE0340`](#smaller-forms) | `nameof(List<>)` (C# 14+) |
| [`IDE0410`](#smaller-forms) | `break outer` instead of `goto` (C# 15+) |

## Project settings

Put these settings in a `Directory.Build.props` file in the root folder of your repository. Every project below that folder gets them. You can also put them in one `.csproj` file.

```xml
<Project>
  <PropertyGroup>
    <!-- dotnet build runs the IDE rules -->
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <!-- Every warning fails the build -->
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <!-- Known security problems in packages stay warnings -->
    <WarningsNotAsErrors>
      NU1901;NU1902;NU1903;NU1904
    </WarningsNotAsErrors>
  </PropertyGroup>
</Project>
```

Without `EnforceCodeStyleInBuild`, the IDE rules run only in the editor. With it, `dotnet build` runs every rule that `.editorconfig` sets to `warning` or `error`. A rule set to `suggestion` still runs only in the editor.

`TreatWarningsAsErrors` turns the warnings into errors, so the build fails. Keep it on. When the rules are only warnings, a second `dotnet build` with no code changes doesn't print them again, so an agent that builds twice sees no warnings. An error appears on every build until someone fixes the code.

`WarningsNotAsErrors` keeps one kind of warning as a warning. NuGet warns about packages with a known security problem (`NU1901` to `NU1904`). Without this line, such a warning becomes an error, and the restore fails before the build checks any code. In a test, a project with Entity Framework Core 10.0.0 failed this way.

If your codebase already has many warnings, leave out `TreatWarningsAsErrors` at first. Fix the style rules with [`dotnet format`](#fix-old-code-with-dotnet-format), and then change `warning` to `error` in `.editorconfig` for the rules you have fixed. A rule set to `error` fails the build on every run, and your other warnings stay warnings. When the old warnings are gone, add `TreatWarningsAsErrors`.

You don't need `<LangVersion>` for these rules. They read the C# version that the project already uses.

## The .editorconfig file

Save this file as `.editorconfig` in the root folder of your repository, next to the solution file. Most rules have two lines. The first line sets the option to the newer form, and the second line makes a violation a warning. For every rule except `IDE0161`, the newer form is already the default. The first line keeps the rule working if another config file changes that default. If you already have an `.editorconfig` file, copy the lines under `[*.cs]` into your own `[*.cs]` section.

```ini
# Rules for modern C#. The build checks them only when the
# project sets EnforceCodeStyleInBuild to true.
# A rule stays silent when the project's C# version does not
# have the newer form.
root = true

[*.cs]

# Files and namespaces
# namespace App; (C# 10)
csharp_style_namespace_declarations = file_scoped
dotnet_diagnostic.IDE0161.severity = warning
# Top-level statements instead of Main (C# 9)
csharp_style_prefer_top_level_statements = true
dotnet_diagnostic.IDE0210.severity = warning
# using var with no braces (C# 8)
csharp_prefer_simple_using_statement = true
dotnet_diagnostic.IDE0063.severity = warning

# Null checks
# is null instead of ReferenceEquals(x, null)
dotnet_diagnostic.IDE0041.severity = warning
# is null instead of a type check
csharp_style_prefer_null_check_over_type_check = true
dotnet_diagnostic.IDE0150.severity = warning
# ?. instead of x == null ? null : x.Y
dotnet_style_null_propagation = true
dotnet_diagnostic.IDE0031.severity = warning
# handler?.Invoke() instead of an if
csharp_style_conditional_delegate_call = true
dotnet_diagnostic.IDE1005.severity = warning
# ?? instead of x != null ? x : y
dotnet_style_coalesce_expression = true
dotnet_diagnostic.IDE0029.severity = warning
dotnet_diagnostic.IDE0030.severity = warning
dotnet_diagnostic.IDE0270.severity = warning
# ??= instead of if (x == null) x = y (C# 8)
dotnet_style_prefer_compound_assignment = true
dotnet_diagnostic.IDE0074.severity = warning
# ?? throw instead of an if before an assignment
csharp_style_throw_expression = true
dotnet_diagnostic.IDE0016.severity = warning
# ThrowIfNull and the other throw helpers (.NET 6+)
dotnet_diagnostic.CA1510.severity = warning
dotnet_diagnostic.CA1511.severity = warning
dotnet_diagnostic.CA1512.severity = warning
dotnet_diagnostic.CA1513.severity = warning

# Pattern matching
# is string s instead of as and a null check
csharp_style_pattern_matching_over_as_with_null_check = true
dotnet_diagnostic.IDE0019.severity = warning
dotnet_diagnostic.IDE0260.severity = warning
# is int n instead of is int and a cast
csharp_style_pattern_matching_over_is_with_cast_check = true
dotnet_diagnostic.IDE0020.severity = warning
# switch expression (C# 8)
csharp_style_prefer_switch_expression = true
dotnet_diagnostic.IDE0066.severity = warning
# is >= 'a' and <= 'z', is not (C# 9)
csharp_style_prefer_pattern_matching = true
dotnet_diagnostic.IDE0078.severity = warning
csharp_style_prefer_not_pattern = true
dotnet_diagnostic.IDE0083.severity = warning
# { Start.Y: 0 } (C# 10)
csharp_style_prefer_extended_property_pattern = true
dotnet_diagnostic.IDE0170.severity = warning

# Objects and collections
# Target-typed new() (C# 9)
csharp_style_implicit_object_creation_when_type_is_apparent = true
dotnet_diagnostic.IDE0090.severity = warning
# Collection expressions [1, 2, 3] (C# 12)
dotnet_style_collection_initializer = true
dotnet_style_prefer_collection_expression = true
dotnet_diagnostic.IDE0028.severity = warning
dotnet_diagnostic.IDE0300.severity = warning
dotnet_diagnostic.IDE0301.severity = warning
dotnet_diagnostic.IDE0302.severity = warning
dotnet_diagnostic.IDE0303.severity = warning
dotnet_diagnostic.IDE0304.severity = warning
dotnet_diagnostic.IDE0306.severity = warning
# Auto-properties, and the field keyword (C# 14)
dotnet_style_prefer_auto_properties = true
dotnet_diagnostic.IDE0032.severity = warning
csharp_style_prefer_simple_property_accessors = true
dotnet_diagnostic.IDE0360.severity = warning

# Smaller forms
# s[^1] and s[..^1] (C# 8)
csharp_style_prefer_index_operator = true
dotnet_diagnostic.IDE0056.severity = warning
csharp_style_prefer_range_operator = true
dotnet_diagnostic.IDE0057.severity = warning
# out var (C# 7) and default (C# 7.1)
csharp_style_inlined_variable_declaration = true
dotnet_diagnostic.IDE0018.severity = warning
csharp_prefer_simple_default_expression = true
dotnet_diagnostic.IDE0034.severity = warning
# Swap with a tuple (C# 7)
csharp_style_prefer_tuple_swap = true
dotnet_diagnostic.IDE0180.severity = warning
# {count} instead of {count.ToString()}
dotnet_style_prefer_simplified_interpolation = true
dotnet_diagnostic.IDE0071.severity = warning
# nameof instead of typeof(T).Name
dotnet_diagnostic.IDE0082.severity = warning
# nameof for a parameter name in an attribute (C# 11)
dotnet_diagnostic.IDE0280.severity = warning
# Method group instead of x => M(x) (C# 11)
csharp_style_prefer_method_group_conversion = true
dotnet_diagnostic.IDE0200.severity = warning
# System.Threading.Lock (C# 13, .NET 9)
csharp_prefer_system_threading_lock = true
dotnet_diagnostic.IDE0330.severity = warning
# nameof(List<>) (C# 14)
csharp_style_prefer_unbound_generic_type_in_nameof = true
dotnet_diagnostic.IDE0340.severity = warning
# break outer instead of goto (C# 15)
csharp_style_prefer_labeled_jump_statements = true
dotnet_diagnostic.IDE0410.severity = warning

# Editor hints only. The build skips these.
# Primary constructors (C# 12)
csharp_style_prefer_primary_constructors = true
dotnet_diagnostic.IDE0290.severity = suggestion
# [.. query] instead of query.ToList() (C# 12)
dotnet_diagnostic.IDE0305.severity = suggestion
# "ABC"u8 instead of a byte array (C# 11)
csharp_style_prefer_utf8_string_literals = true
dotnet_diagnostic.IDE0230.severity = suggestion

# Code that a tool writes, such as EF Core migrations
[{Migrations,**/Migrations}/*.cs]
generated_code = true
```

The file sets each severity with a `dotnet_diagnostic.IDE0161.severity` line. A shorter form puts the severity after the option, as in `csharp_style_namespace_declarations = file_scoped:warning`. In a .NET 8 project, the build ignores that form unless you also set `<AnalysisLevel>` to 9 or higher. The longer form works on every target. A few rules have only the severity line, because they have no option or the default of their option is the newer form.

The last section marks EF Core migrations as generated code, so the rules skip them. `dotnet ef migrations add` writes a namespace block, and without this section the build fails with `IDE0161`.

To turn off one rule, set its severity to `none`, as in `dotnet_diagnostic.IDE0210.severity = none`. To skip it for a few lines, put `#pragma warning disable IDE0161` before them and `#pragma warning restore IDE0161` after them.

## Files and namespaces

`IDE0161` asks for a file-scoped namespace. `IDE0063` asks for `using var` when the `using` block runs to the end of the method. `IDE0210` asks for [top-level statements](#top-level-statements-c-9) when `Main` is in a simple class that isn't `public`. The code below fails the build.

```csharp
// IDE0161 flags the namespace block
namespace Shop.Billing
{
    public class InvoiceWriter
    {
        public void Save(string path, string text)
        {
            // IDE0063 flags the using block
            using (var file = File.CreateText(path))
            {
                file.Write(text);
            }
        }
    }
}
```

The same code in the form that the rules ask for builds without an error.

```csharp
namespace Shop.Billing;

public class InvoiceWriter
{
    public void Save(string path, string text)
    {
        using var file = File.CreateText(path);
        file.Write(text);
    }
}
```

## Null checks

These rules ask for the short null operators in place of an `if` or a `? :` around `null`. No rule flags a plain `x == null`. `IDE0041` flags only `ReferenceEquals(x, null)` and `(object)x == null`. The four `CA` rules are code-quality rules, and they also need the helper method in your target framework. `CA1510` reports from .NET 6, `CA1511` and `CA1513` from .NET 7, and `CA1512` from .NET 8.

```csharp
public class Shipment
{
    private readonly string _address;
    private List<string>? _notes;

    public event EventHandler? Sent;

    public Shipment(string address)
    {
        // IDE0016 and CA1510 flag this check
        if (address == null)
        {
            throw new ArgumentNullException(nameof(address));
        }
        _address = address;
    }

    // IDE0029 flags the ? : with a null check
    public string To(string? name) =>
        name != null ? name : _address;

    public void AddNote(string note)
    {
        // IDE0074 flags this if
        if (_notes == null)
        {
            // IDE0028 flags new List<string>()
            _notes = new List<string>();
        }
        _notes.Add(note);
    }

    // IDE0041 flags ReferenceEquals
    public static bool IsMissing(object? item) =>
        ReferenceEquals(item, null);

    public void Send()
    {
        // IDE1005 flags the null check before the call
        var handler = Sent;
        if (handler != null)
        {
            handler(this, EventArgs.Empty);
        }
    }
}
```

The new forms are shorter, and each one keeps the same behavior.

```csharp
public class Shipment
{
    private readonly string _address;
    private List<string>? _notes;

    public event EventHandler? Sent;

    public Shipment(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        _address = address;
    }

    public string To(string? name) => name ?? _address;

    public void AddNote(string note)
    {
        _notes ??= [];
        _notes.Add(note);
    }

    public static bool IsMissing(object? item) => item is null;

    public void Send() => Sent?.Invoke(this, EventArgs.Empty);
}
```

For the operators, see [Null-coalescing operators](#null-coalescing-operators--and-).

## Pattern matching rules

These rules ask for patterns in place of `as`, casts, `switch` statements and `&&` chains. `IDE0078` and `IDE0083` need C# 9, and `IDE0170` needs C# 10. `IDE0019` stays silent when the type has its own `!=` operator, as every record does, because `is` doesn't call that operator.

```csharp
public static class Shapes
{
    public static double Area(object shape)
    {
        // IDE0019 flags as with a null check
        var circle = shape as Circle;
        if (circle != null)
        {
            return Math.PI * circle.R * circle.R;
        }
        // IDE0020 flags is with a cast
        if (shape is Square)
        {
            var square = (Square)shape;
            return square.Side * square.Side;
        }
        return 0;
    }

    // IDE0066 flags the switch statement
    public static string Size(int count)
    {
        switch (count)
        {
            case 0: return "none";
            case 1: return "one";
            default: return "many";
        }
    }

    // IDE0078 flags the && chain
    public static bool IsDigit(char c) => c >= '0' && c <= '9';

    // IDE0083 and IDE0078 flag !(o is string)
    public static bool IsNotText(object o) => !(o is string);

    // IDE0170 flags the nested property pattern
    public static bool StartsAtZero(Line line) =>
        line is { Start: { X: 0 } };
}

public class Circle { public double R { get; set; } }
public class Square { public double Side { get; set; } }
public record Spot(int X, int Y);
public record Line(Spot Start, Spot End);
```

The fixed version uses the same types.

```csharp
public static class Shapes
{
    public static double Area(object shape)
    {
        if (shape is Circle circle)
        {
            return Math.PI * circle.R * circle.R;
        }
        if (shape is Square square)
        {
            return square.Side * square.Side;
        }
        return 0;
    }

    public static string Size(int count) => count switch
    {
        0 => "none",
        1 => "one",
        _ => "many",
    };

    public static bool IsDigit(char c) => c is >= '0' and <= '9';

    public static bool IsNotText(object o) => o is not string;

    public static bool StartsAtZero(Line line) =>
        line is { Start.X: 0 };
}
```

For all the pattern forms, see [Pattern matching](#pattern-matching).

## Objects and collections

`IDE0090` asks for `new()` when the type is already on the left. The collection rules ask for [collection expressions](#collection-expressions-c-12) (C# 12+). `IDE0032` asks for an auto-property when a property only returns a field.

```csharp
public class Basket
{
    // IDE0090 flags new StringBuilder()
    private readonly StringBuilder _log = new StringBuilder();
    // IDE0028 and IDE0090 flag new List<string>()
    private readonly List<string> _items = new List<string>();
    // IDE0032 flags a field that only backs a property
    private readonly string _owner;

    public Basket(string owner)
    {
        _owner = owner;
    }

    public string Owner
    {
        get { return _owner; }
    }

    // IDE0300 flags new int[] { ... }
    public static readonly int[] Sizes = new int[] { 1, 5, 10 };

    // IDE0301 flags Array.Empty
    public static string[] NoTags() => Array.Empty<string>();

    // IDE0306, IDE0028 and IDE0090 flag new List<string>(...)
    public List<string> Copy() => new List<string>(_items);

    public override string ToString() => _log.ToString();
}
```

Each fix is shorter than the line it replaces.

```csharp
public class Basket
{
    private readonly StringBuilder _log = new();
    private readonly List<string> _items = [];

    public Basket(string owner)
    {
        Owner = owner;
    }

    public string Owner { get; }

    public static readonly int[] Sizes = [1, 5, 10];

    public static string[] NoTags() => [];

    public List<string> Copy() => [.. _items];

    public override string ToString() => _log.ToString();
}
```

On C# 14 and later, `IDE0032` also flags a property whose setter has logic, and asks for the `field` keyword in place of the private field. `IDE0360` then asks for `get;` in place of `get { return field; }`.

```csharp
public class Thermostat
{
    private int _target;

    // On C# 14, IDE0032 flags the private field
    public int Target
    {
        get => _target;
        set => _target = Math.Clamp(value, 5, 30);
    }
}
```

The fix keeps the logic in the setter and removes the field.

```csharp
public class Thermostat
{
    public int Target
    {
        get;
        set => field = Math.Clamp(value, 5, 30);
    }
}
```

## Smaller forms

Each of the other rules asks for one small change. The newest ones are `IDE0330` for `System.Threading.Lock` (C# 13+), `IDE0340` for `nameof(List<>)` (C# 14+) and `IDE0410` for [labeled `break`](#loops) (C# 15+).

```csharp
public class Counter
{
    // IDE0330 flags an object used as a lock
    private readonly object _gate = new();
    private int _value;

    public void Add()
    {
        lock (_gate) { _value++; }
    }

    // IDE0056 flags s.Length - 1
    public static char Last(string s) => s[s.Length - 1];

    // IDE0057 flags Substring
    public static string DropLast(string s) =>
        s.Substring(0, s.Length - 1);

    public static int ToNumber(string s)
    {
        // IDE0018 flags the separate declaration
        int n;
        return int.TryParse(s, out n) ? n : 0;
    }

    // IDE0071 flags ToString() inside the braces
    public static string Show(int count) =>
        $"{count.ToString()} items";

    // IDE0082 flags typeof(...).Name
    public static string Name() => typeof(Counter).Name;

    // IDE0200 flags a lambda that only calls a method
    public static int Evens(int[] n) => n.Count(x => IsEven(x));

    static bool IsEven(int x) => x % 2 == 0;

    // IDE0340 flags a type argument inside nameof
    public static string ListName() => nameof(List<int>);
}
```

The fixed class uses the newest form for each line.

```csharp
public class Counter
{
    private readonly Lock _gate = new();
    private int _value;

    public void Add()
    {
        lock (_gate) { _value++; }
    }

    public static char Last(string s) => s[^1];

    public static string DropLast(string s) => s[..^1];

    public static int ToNumber(string s) =>
        int.TryParse(s, out var n) ? n : 0;

    public static string Show(int count) => $"{count} items";

    public static string Name() => nameof(Counter);

    public static int Evens(int[] n) => n.Count(IsEven);

    static bool IsEven(int x) => x % 2 == 0;

    public static string ListName() => nameof(List<>);
}
```

`IDE0330` needs both C# 13 and .NET 9, because `Lock` is a .NET 9 type. It stayed silent on .NET 8 with C# 13, and on .NET 11 with C# 12.

## Rules left as editor hints

Three rules in the file are set to `suggestion`. The build doesn't run a rule at that level, so these three show only in your editor. To make one of them fail the build too, change `suggestion` to `warning`.

- `IDE0290` asks for a primary constructor (C# 12+). Any method in the class can change a primary constructor parameter. If such a change would be a bug, keep a `readonly` field.
- `IDE0305` asks for `[.. query]` instead of `query.ToList()` (C# 12+). In a test on real code, it flagged LINQ queries that end in `ToList()`, and `ToList()` at the end of a query is often easier to read.
- `IDE0230` asks for `"ABC"u8` instead of a `byte` array (C# 11+). The `u8` form fits bytes that are text, but not other bytes, such as the first bytes of a file format.

## Fix old code with dotnet format

`dotnet format` applies the fixes for these rules. Run it in the folder of your solution or project file when you add this `.editorconfig` file to an existing codebase.

```bash
dotnet format
```

It changes your files in place, so commit your work first and review the changes. In a test on .NET 11, the code broke 44 of the rules, and one run fixed all of them. That included the `field` keyword, `with(...)` and `p?.Name = x`. It also turned a `Main` method into top-level statements, because `IDE0210` asks for them. On .NET 8 and with C# 10, two runs fixed everything, and no fix used a feature that the project's C# version doesn't have.

## It follows your C# version

Each rule checks the C# version of the project before it reports anything. If your version doesn't have the newer form, the rule stays silent, so the file never asks for a feature that your compiler doesn't have. The same old code, built with this file and the project settings above, gave these results. C# 15 is a .NET 11 project, and C# 12 is a .NET 8 project, each on its default version.

| Rule | C#&nbsp;15 | C#&nbsp;12 | C#&nbsp;10 |
|---|---|---|---|
| `IDE0410` `break outer` | Fails | Silent | Silent |
| `IDE0340` `nameof(List<>)` | Fails | Silent | Silent |
| `IDE0032` with `field` | Fails | Silent | Silent |
| `IDE0031` `p?.Name = x` | Fails | Silent | Silent |
| `IDE0330` `Lock` | Fails | Silent | Silent |
| `IDE0028` with `with(...)` | Fails | Silent | Silent |
| `IDE0300` to `IDE0306` | Fails | Fails | Silent |
| `IDE0200` method group | Fails | Fails | Silent |
| Rules up to C# 10 | Fails | Fails | Fails |

The C# 10 column is the same for .NET 8 and for .NET 11, both with `<LangVersion>10</LangVersion>`. On C# 10, `IDE0028` still flags a list that you fill with `Add` calls. There it asks for a collection initializer, `new List<int> { 1, 2 }`, which C# 10 has. With `<LangVersion>7.3</LangVersion>`, only the rules for C# 7 forms and older reported anything, such as `out var` and `is string s`.

On C# 15, `IDE0028` also flags a `HashSet<string>` that you create with a comparer and fill with an initializer, because C# 15 can write it as `[with(StringComparer.OrdinalIgnoreCase), "a", "b"]`. On C# 14, `IDE0031` also flags `if (p != null) p.Name = "Ana";`, because C# 14 allows `?.` on the left side of an assignment.

## Using it with coding agents

A coding agent such as Claude Code, GitHub Copilot or Cursor can run `dotnet build` after it changes code. When a rule fails, the error names the rule, the file and the line, as in `error IDE0161: Convert to file-scoped namespace`. It also links to the rule's page on Microsoft Learn. The agent reads the error and fixes the code. The build checks the code that the agent wrote, so the result doesn't depend on what the model learned.

- Tell the agent in your `AGENTS.md` or `CLAUDE.md` file to run `dotnet build` before it reports that the work is done.
- Give the agent the [modern C# skill](https://github.com/milanm/csharp-cheatsheet/tree/main/skills) too. It tells the agent which features your C# version has before it writes code, and the build reports what the agent still gets wrong.
- The agent can run `dotnet format` to fix most of these errors in one step.

Some features have no rule, so the build can't ask for them. These include records, `init` and `required` members, raw string literals, list patterns, `global using`, extension members and union types. String interpolation in place of `string.Format` has no rule either. For these, you depend on the skill or on a code review. Nullable reference types are a project setting, `<Nullable>enable</Nullable>`, and not a style rule. The [C# version history](https://csharpcheatsheet.dev/csharp-versions/) shows what each version added, with before and after code.

**Additional resources:**

- [Code-style rules (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/)
- [Enforce code style on build (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview#code-style-analysis)
- [Rule severity and how to configure it (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/configuration-options)
- [EnforceCodeStyleInBuild and AnalysisLevel (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#code-analysis-properties)
