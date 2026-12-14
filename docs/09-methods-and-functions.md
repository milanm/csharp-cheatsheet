<div id="methods-and-functions"></div>

# Methods and functions

Methods are the fundamental building blocks of C# programs that encapsulate behavior and logic. They provide a way to organize code into reusable units, improving maintainability and readability. 

C# offers various ways to define methods with different parameter types, return values, and syntax options to accommodate different programming styles and needs.

## Basic method syntax

```csharp
// Instance method
public int Add(int a, int b)
{
    return a + b;
}

// Static method
public static double CalculateArea(double radius)
{
    return Math.PI * radius * radius;
}

// Void method (no return value)
public void PrintMessage(string message)
{
    Console.WriteLine(message);
}
```

## Expression-bodied members (C# 6.0+)

Expression-bodied members provide a concise syntax for methods, properties, and other members that can be represented by a single expression.

```csharp
// Expression-bodied method (one-line methods)
public int Multiply(int a, int b) => a * b;

// Expression-bodied property
public string FullName => $"{FirstName} {LastName}";
```

## Method parameters

C# provides flexible parameter passing options to handle different programming scenarios.

```csharp
// Optional parameters
public void Greet(string name, string greeting = "Hello")
{
    Console.WriteLine($"{greeting}, {name}!");
}

// Named arguments
Greet(greeting: "Hi", name: "Alice");

// Ref parameters (pass by reference)
public void Swap(ref int a, ref int b)
{
    int temp = a;
    a = b;
    b = temp;
}
// Usage: Swap(ref x, ref y);

// Out parameters (for returning multiple values)
public bool TryParse(string input, out int result)
{
    return int.TryParse(input, out result);
}
// Usage: bool success = TryParse("123", out int number);

// In parameters (read-only reference - C# 7.2+)
public double CalculateDistance(in Point p1, in Point p2)
{
    // p1 and p2 cannot be modified
    return Math.Sqrt(Math.Pow(p2.X - p1.X, 2) + Math.Pow(p2.Y - p1.Y, 2));
}

// Ref readonly parameters (C# 12+) - pass by reference, callee can't modify,
// and unlike 'in' the caller is expected to pass a variable (warning otherwise)
public double Length(ref readonly Vector3 v) => Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);

// Params array (variable number of arguments)
public int Sum(params int[] numbers)
{
    int total = 0;
    foreach (int number in numbers)
    {
        total += number;
    }
    return total;
}
// Usage: Sum(1, 2, 3, 4, 5);

// Params collections (C# 13+) - params works with spans, IEnumerable<T>, List<T>, etc.
// ReadOnlySpan<T> avoids the array allocation on every call
public int Sum(params ReadOnlySpan<int> numbers)
{
    int total = 0;
    foreach (int number in numbers)
    {
        total += number;
    }
    return total;
}

public void Log(params IEnumerable<string> messages) { /* ... */ }
```

## Local functions (C# 7.0+)

Local functions allow you to define methods inside other methods, encapsulating helper logic that is only relevant to the containing method.

```csharp
public int Factorial(int n)
{
    // Local function defined inside another method
    int CalculateFactorial(int number)
    {
        if (number <= 1) return 1;
        return number * CalculateFactorial(number - 1);
    }
    
    return CalculateFactorial(n);
}
```

## Extension methods

Extension methods allow you to add methods to existing types without modifying the original type, making them particularly useful for extending types you don't control.

```csharp
// Must be defined in a non-nested, non-generic static class
public static class StringExtensions
{
    // Extension method for string type
    public static bool IsNullOrEmpty(this string value)
    {
        return string.IsNullOrEmpty(value);
    }
    
    // Extension method with parameters
    public static string Truncate(this string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength);
    }
}

// Usage
string text = "Hello, World!";
bool isEmpty = text.IsNullOrEmpty(); // false
string truncated = text.Truncate(5); // "Hello"
```

## Extension members (C# 14+)

C# 14 adds `extension` blocks. Besides methods, you can now declare extension **properties**, **static** members, and **operators** for a type you don't own. The old `this` parameter syntax still works and compiles to the same IL, so existing extension methods can be moved into a block without a breaking change.

```csharp
// Still a top-level, non-generic static class
public static class EnumerableExtensions
{
    // Extension block: 'source' is the receiver, in scope for every instance member
    extension<T>(IEnumerable<T> source)
    {
        // Extension property
        public bool IsEmpty => !source.Any();

        // Extension method (same as the old 'this' form)
        public IEnumerable<T> WhereNotNull() => source.Where(x => x is not null);

        // Type parameters that belong to the member, not the receiver, go on the member
        public IEnumerable<TResult> MapTo<TResult>(Func<T, TResult> map) => source.Select(map);
    }

    // Receiver type only (no name): members act as static members of the type
    extension<T>(IEnumerable<T>)
    {
        public static IEnumerable<T> Identity => Enumerable.Empty<T>();

        public static IEnumerable<T> Combine(IEnumerable<T> a, IEnumerable<T> b) => a.Concat(b);

        // User-defined operator as an extension
        public static IEnumerable<T> operator +(IEnumerable<T> left, IEnumerable<T> right) => left.Concat(right);
    }
}

// Usage
IEnumerable<int> numbers = [1, 2, 3];
bool empty = numbers.IsEmpty;                      // Extension property
var doubled = numbers.MapTo(n => n * 2);
var none = IEnumerable<int>.Identity;              // Static extension property
IEnumerable<int> more = [4, 5];
var both = numbers + more;                         // Extension operator

// Extension indexers (C# 15) - the block must name the receiver
public static class SequenceIndexer
{
    extension(IEnumerable<int> sequence)
    {
        public int this[int index] => sequence.ElementAt(index);
    }
}
int third = Enumerable.Range(1, 10)[2]; // 3
```

Rules to remember: an extension block does not create a scope, so all members in the containing static class need unique signatures. A type parameter goes either on the `extension` declaration or on the member, never both.

## Lambda expressions

Lambda expressions provide a concise way to create anonymous functions, especially useful for LINQ queries, event handlers, and functional programming patterns.

```csharp
// Func delegate (takes parameters, returns a value)
Func<int, int, int> add = (a, b) => a + b;
int sum = add(2, 3); // 5

// Action delegate (takes parameters, returns void)
Action<string> print = message => Console.WriteLine(message);
print("Hello!"); // Prints "Hello!"

// Predicate delegate (takes parameters, returns bool)
Predicate<int> isEven = number => number % 2 == 0;
bool result = isEven(4); // true

// Multi-line lambda
Func<int, int> factorial = n =>
{
    int result = 1;
    for (int i = 1; i <= n; i++)
    {
        result *= i;
    }
    return result;
};
```

### Default parameters in lambdas (C# 12)

Lambdas can now have default values for parameters:

```csharp
var add = (int x, int y = 10) => x + y;   // A default value needs explicit parameter types
int result = add(5);      // 15
int other = add(5, 3);    // 8
```

### Parameter modifiers without types (C# 14)

`ref`, `in`, `out`, `scoped`, and `ref readonly` can be applied to lambda parameters without spelling out the parameter types. Only `params` still needs an explicitly typed list.

```csharp
delegate bool TryParse<T>(string text, out T result);

// Before C# 14 you had to type every parameter to use a modifier
TryParse<int> parseOld = (string text, out int result) => int.TryParse(text, out result);

// C# 14
TryParse<int> parse = (text, out result) => int.TryParse(text, out result);
```

## Method overloading

Method overloading allows multiple methods with the same name but different parameter lists, providing flexibility in how a method can be called.

```csharp
// Method overloading (same name, different parameters)
public void Display(int value)
{
    Console.WriteLine($"Integer: {value}");
}

public void Display(string value)
{
    Console.WriteLine($"String: {value}");
}

public void Display(int value, string format)
{
    Console.WriteLine($"Formatted: {value.ToString(format)}");
}
```

**Additional resources:**

- [Methods (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/methods)
- [Expression-bodied members (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/statements-expressions-operators/expression-bodied-members)
- [Method parameters (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/method-parameters)
- [Extension methods (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)
- [Extension declaration, C# 14 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/extension)
- [Lambda expressions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/lambda-expressions)

