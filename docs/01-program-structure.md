<div id="program-structure"></div>

# Program structure

A C# program starts either in the top-level statements of one file or in a `Main` method. This page shows both, the commands that create and run a program, and the project file that holds the settings.

## Create and run a project

The `dotnet` command line comes with the .NET SDK. It creates, builds and runs projects.

```bash
dotnet new console -o HelloApp   # A new console project in the HelloApp folder
cd HelloApp
dotnet run                       # Build and run
dotnet build                     # Build only
dotnet watch                     # Run, and restart after every change you save
dotnet test                      # Run the tests in a test project
```

For a quick script, a single `.cs` file is enough, and `dotnet run app.cs` runs it without a project. [File-based apps](#file-based-apps-net-10) shows how.

## Top-level statements (C# 9+)

The statements at the top of `Program.cs` are the program. The compiler puts them into a `Main` method for you. Only one file in a project can have top-level statements, and type declarations go after the statements.

```csharp
// Program.cs: the whole program
Console.WriteLine("Hello, World!");

if (args.Length > 0)                    // Command-line arguments are in args
{
    Console.WriteLine($"Hi, {args[0]}");
}

await Task.Delay(100);                  // await works here too
return 0;                               // Optional exit code

// Types come after the statements
record Greeting(string Text);
```

## The Main method

Before C# 9, every program had a `Main` method, and you can still write one. It must be `static`. It can return `void`, `int`, `Task` or `Task<int>`, and it can take the command-line arguments as `string[] args`.

```csharp
namespace HelloApp;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.WriteLine($"Started with {args.Length} arguments");
        await Task.Delay(100);
        return 0;                       // 0 means success to the caller
    }
}
```

## The project file

The `.csproj` file holds the project settings. A new console project on .NET 11 looks like this:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

- `TargetFramework` picks the .NET version, and with it the C# version: `net11.0` means C# 15.
- `ImplicitUsings` adds the common namespaces to every file. For a console project these are `System`, `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Net.Http.Json`, `System.Threading` and `System.Threading.Tasks`.
- `Nullable` turns on the warnings for `null`, described in [Nullable types](#nullable-types).

Add a NuGet package with `dotnet add package Serilog`. The command writes a `PackageReference` line into the project file.

## Input and output

`Console` reads from the keyboard and writes to the screen. Errors go to standard error, so a script that calls your program can tell them apart from normal output.

```csharp
Console.Write("Your name: ");
string? name = Console.ReadLine();             // null when the input ends
Console.WriteLine($"Hello, {name ?? "stranger"}!");

Console.Error.WriteLine("Something went wrong");

string? home = Environment.GetEnvironmentVariable("HOME");   // An environment variable
Environment.ExitCode = 1;                      // Exit code without returning from Main
```

**Additional resources:**

- [Top-level statements (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements)
- [Main() and command-line arguments (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/main-command-line)
- [.NET CLI overview (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/core/tools/)
- [Implicit using directives (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/overview#implicit-using-directives)
