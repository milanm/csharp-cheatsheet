<div id="comments"></div>

# Comments

Comments explain code to the people who read it, and the compiler ignores them. C# has three kinds: single-line (`//`), multi-line (`/* */`) and XML documentation comments (`///`), which IDEs show as tooltips.

```csharp
// This is a single-line comment

/* This is a 
   multi-line comment */

/// <summary>
/// XML documentation comment used to generate documentation
/// </summary>
public void DocumentedMethod() { }
```

XML documentation comments can include various tags to document parameters, return values, exceptions, etc.

```csharp
/// <summary>
/// Adds two integers and returns the result
/// </summary>
/// <param name="a">First integer</param>
/// <param name="b">Second integer</param>
/// <returns>The sum of the two integers</returns>
/// <exception cref="OverflowException">
/// Thrown when the sum is too large
/// </exception>
public int Add(int a, int b) => a + b;
```

**Additional resources:**

- [Microsoft Docs: XML Documentation Comments](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/xmldoc/)
- [C# Coding Conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)

