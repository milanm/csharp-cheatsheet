<div id="code-organization"></div>

# Code organization

How you organize your C# code significantly impacts its readability, maintainability, and extensibility. Well-organized code follows consistent patterns, respects separation of concerns, and leverages language features to create clear boundaries between components. 

Modern C# includes numerous features that help enforce good code organization principles.

## Namespaces

Namespaces in C# provide a way to organize code into logical groups and prevent naming conflicts. They create a hierarchical structure for your types (yes, they can be nested), making large codebases more manageable and allowing for intuitive navigation.

```csharp
// Namespace declaration
namespace MyApplication.DataAccess
{
    public class Database
    {
        // Class implementation
    }
}

// File-scoped namespaces (C# 10.0+)
namespace MyApplication.Business;

public class Customer
{
    // Class implementation
}
```

### Namespace organization best practices

1. Structure namespaces to reflect logical organization, not folder structure
2. Consider using a company or project name as the top-level namespace
3. Group related functionality within namespace hierarchies
4. Avoid deeply nested namespaces (more than 3-4 levels)
5. Don't put different functionality in the same namespace just because they're in the same assembly

## Using directives

Using directives specify which namespaces are referenced in your code, allowing you to use types from those namespaces without fully qualifying them. They improve code readability by reducing repetition.

```csharp
// Global using (C# 10.0+), applies to every file in the project.
// Many projects keep them together in one file, such as GlobalUsings.cs.
// Global using directives come before all other using directives.
global using System;
global using System.Collections.Generic;
global using System.Threading.Tasks;

// Import namespace
using System.Linq;
using System.Text;

// Alias namespace
using IO = System.IO;

// Static imports (C# 6.0+)
using static System.Math;
using static System.Console;

// Using aliases for types (C# 12+)
using Point = (int X, int Y);
using CustomerName = string;
using RGB = (byte Red, byte Green, byte Blue);

```

### Using directives best practices

1. Place `using` directives at the top of the file, outside of namespace declarations
2. Order `using` directives alphabetically, with System namespaces first
3. Use `global using` for commonly used namespaces across many files
4. Use static imports sparingly and only for frequently used static members
5. Consider using aliases to improve readability or avoid ambiguity

## File-scoped types (C# 11+)

File-scoped types are accessible only within the file where they're defined, allowing you to create helper classes, interfaces, or enums that are truly private to their implementation file. This reduces the public API surface and prevents accidental usage.

```csharp
// File: UserService.cs
namespace MyApp.Services;

// File-scoped type - only accessible within this file
file class UserValidator
{
    public bool Validate(User user) => !string.IsNullOrEmpty(user.Name);
}

// A public class can use the file-scoped type inside its method bodies.
// It can't use it as the type of a field, property, parameter or return value.
public class UserService
{
    public bool RegisterUser(User user)
    {
        var validator = new UserValidator();
        if (!validator.Validate(user))
            return false;
            
        // Register user logic
        return true;
    }
}

// File: Utils.cs
file static class StringExtensions  // Only visible in this file
{
    public static bool IsValidEmail(this string email) =>
        email.Contains('@') && email.Contains('.');
}
```

## Partial classes and members

Partial classes allow splitting a class, struct, or interface definition across multiple files. This can be useful for separating generated code from hand-written code or dividing large classes by functionality. Partial **members** let a source generator fill in an implementation you only declared: methods since C# 3, properties and indexers since C# 13, constructors and events since C# 14.

```csharp
// File: Customer.cs
public partial class Customer
{
    public int Id { get; set; }
    public string Name { get; set; }
    
    public void Save()
    {
        // Implementation
    }
}

// File: Customer.Orders.cs
public partial class Customer
{
    public List<Order> Orders { get; } = new List<Order>();
    
    public void AddOrder(Order order)
    {
        Orders.Add(order);
    }
}

// File: Customer.Validation.cs
public partial class Customer
{
    public bool Validate()
    {
        // Validation logic
        return !string.IsNullOrEmpty(Name);
    }
}

// Partial members: one defining declaration, one implementing declaration
// File: Settings.cs (hand-written)
public partial class Settings
{
    public partial string ConnectionString { get; set; }   // Partial property (C# 13+)
    public partial Settings(string path);                   // Partial constructor (C# 14+)
    public partial event EventHandler? Changed;             // Partial event (C# 14+)
    private partial void OnLoaded();                        // Partial method
}

// File: Settings.g.cs (typically generated)
public partial class Settings
{
    private string _connectionString = "";
    public partial string ConnectionString
    {
        get => _connectionString;
        set => _connectionString = value ?? throw new ArgumentNullException(nameof(value));
    }

    // Only the implementing declaration may include a this(...) or base(...) initializer
    public partial Settings(string path)
    {
        ConnectionString = File.ReadAllText(path);
    }

    // The implementing declaration of an event must have add and remove
    public partial event EventHandler? Changed
    {
        add => _changed += value;
        remove => _changed -= value;
    }
    private EventHandler? _changed;

    private partial void OnLoaded() { /* ... */ }
}
```

## Access modifiers

Access modifiers control the visibility and accessibility of types and type members. Properly applied access modifiers create clear boundaries and enforce encapsulation.

```csharp
// Access modifiers
public class AccessModifierDemo
{
    public int PublicField;                        // Accessible from anywhere
    private int _privateField;                     // Accessible only within the class
    protected int ProtectedField;                  // Accessible within the class and derived classes
    internal int InternalField;                    // Accessible within the same assembly
    protected internal int ProtectedInternalField; // Accessible within the same assembly or derived classes
    private protected int PrivateProtectedField;   // Accessible within the same assembly from derived classes
}
```

### Access modifier guidelines

1. **public**: Use for types and members that form your public API
2. **internal**: Use for types and members that should be available within your assembly but not externally
3. **private**: Use for implementation details inside a class that shouldn't be accessible elsewhere
4. **protected**: Use for members that should be accessible to derived classes for customization
5. **protected internal**: Use when both derived classes and code within the assembly need access
6. **private protected**: Use when derived classes within the same assembly (but not external ones) need access

## Properties and indexers

Properties provide a way to expose fields while adding validation, computed values, or extra logic during access. They're a fundamental part of C# that enables proper encapsulation in object-oriented design.

```csharp
public class PropertyDemo
{
    // Auto-implemented property
    public string Name { get; set; }
    
    // Property with an explicit backing field
    private int _age;
    public int Age
    {
        get { return _age; }
        set { _age = value < 0 ? 0 : value; }
    }

    // The field keyword (C# 14+) - same thing without declaring the backing field.
    // 'field' refers to the compiler-generated backing field and is only valid inside accessors.
    public int Hours
    {
        get;
        set => field = value >= 0 ? value : 0;
    }

    // Lazy initialization with field
    public string DisplayName => field ??= ComputeDisplayName();

    // If the type already has a member named 'field', use @field or this.field to reach it
    
    // Expression-bodied property (C# 6.0+)
    public bool IsAdult => Age >= 18;
    
    // Property with different access levels
    public string Email { get; private set; }
    
    // Init-only property (C# 9.0+)
    public string Id { get; init; }
    
    // Required property (C# 11.0+)
    public required string Username { get; set; }
    
    // Indexers
    private string[] _data = new string[10];
    
    public string this[int index]
    {
        get => _data[index];
        set => _data[index] = value;
    }
    
    public string this[string key]
    {
        get => key switch
        {
            "first" => _data[0],
            "last" => _data[^1],   // ^1 is the last element
            _ => throw new ArgumentException("Invalid key")
        };
    }
}
```

## File-based apps (.NET 10)

Since .NET 10 a single `.cs` file can be a complete application. Run it with `dotnet run app.cs`, no project file needed. `#:` directives at the top of the file replace the settings you would otherwise put in a `.csproj`, and C# 14 recognizes them as preprocessor directives. When the script outgrows one file, `dotnet project convert app.cs` turns it into a regular project.

The SDK reads the rest of a `#:` line as the directive's value, so a comment on the same line breaks the build. Put comments on their own line.

```csharp
#!/usr/bin/env -S dotnet --
// NuGet package reference. Without central package management, give a version or @* for the latest.
#:package Spectre.Console@0.49.1
// Use a different SDK, for example for a minimal API
#:sdk Microsoft.NET.Sdk.Web
// Any MSBuild property
#:property TargetFramework=net10.0
// Native AOT publishing is on by default; this turns it off
#:property PublishAot=false
// Reference another project
#:project ../Shared/Shared.csproj

using Spectre.Console;

AnsiConsole.MarkupLine("[green]Hello from a file-based app[/]");
```

```bash
dotnet run app.cs            # Build and run
chmod +x app.cs && ./app.cs  # Run directly on Linux/macOS via the shebang line
dotnet project convert app.cs
```

`#:include` adds other files to the app, so a script can grow past one file before you convert it. It works in .NET 11 and in the .NET 10 SDK from version 10.0.300. In .NET 11, directive values can be quoted, `#:ref` references another file-based app or library, and `#:package`, `#:project`, and `#:ref` accept extra `Name=Value` metadata.

```csharp
// Another source file
#:include helpers.cs
// A .dll becomes an assembly reference (.NET 11)
#:include ./libs/MyLibrary.dll
// Quoted value (.NET 11)
#:property Company="Contoso Tools"
```

**Additional resources:**

- [C# coding conventions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [File-scoped namespaces (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/proposals/csharp-10.0/file-scoped-namespaces)
- [Access modifiers (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/access-modifiers)
- [Properties (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/properties)
- [The field keyword (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/field)
- [Partial members (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/partial-member)
- [File-based apps (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/core/sdk/file-based-apps)

