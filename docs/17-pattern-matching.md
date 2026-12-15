<div id="pattern-matching"></div>

# Pattern matching

A pattern checks the shape of a value: its type, its properties or its elements. Patterns work in `is` expressions and in `switch`, and they replace long chains of `if` statements and casts.

| Example | Pattern | What it does |
|---|---|---|
| `string s` | [Type](#type-patterns) | Checks the type and casts in one step |
| `{ Age: >= 30 }` | [Property](#property-patterns) | Checks the values of properties |
| `(> 0, > 0)` | [Tuple](#tuple-patterns) | Checks several values at once |
| `and` `or` `not` | [Logical](#logical-patterns) | Combines patterns, as in `> 0 and < 10` (C# 9+) |
| `[> 0, ..]` | [List](#list-patterns-c-11) | Checks the elements of an array or a list (C# 11+) |
| `_` | [Discard](#discard-pattern) | Matches anything. Often the last `switch` arm |
| `closed` `union` | [Closed hierarchies and unions](#closed-hierarchies-and-union-types-c-15) | A `switch` covers every case without `_` (C# 15+) |

## Type patterns

**Type patterns** allow you to check the type of an object and cast it in a single operation. This is particularly useful in `is` expressions and switch statements.

```csharp
// Type pattern - check if object is of a specific type
object value = "Hello";

if (value is string text)
{
    // 'text' is the value cast to string, available in this scope
    Console.WriteLine(text.ToUpper());
}

// Switch expression with type patterns (C# 8+)
string GetDisplayName(object item) => item switch
{
    Person p => $"Person: {p.Name}",
    DateTime d => $"Date: {d.ToShortDateString()}",
    int i => $"Number: {i}",
    string s => $"Text: {s}",
    null => "Null value",
    _ => "Unknown type" // Default case
};
```

## Property patterns

**Property patterns** allow you to match properties of an object directly in a pattern. This is useful for filtering or extracting data from complex objects.

```csharp
// Property pattern to match object properties
if (person is { Name: "Alice", Age: >= 30 })
{
    Console.WriteLine("Found Alice who is 30 or older");
}

// Switch expression with property patterns
string GetAgeCategory(Person person) => person switch
{
    { Age: < 13 } => "Child",
    { Age: < 20 } => "Teenager",
    { Age: < 65 } => "Adult",
    _ => "Senior"
};

// Nested property patterns
if (order is { Customer: { Name: "Alice" } })
{
    Console.WriteLine("This is Alice's order");
}
```

## Tuple patterns

**Tuple patterns** allow you to match multiple values at once, making it easy to work with data structures that contain multiple related values.

```csharp
// Tuple pattern
(int x, int y) = (5, 10);

string GetQuadrant(int x, int y) => (x, y) switch
{
    (> 0, > 0) => "First quadrant",
    (< 0, > 0) => "Second quadrant",
    (< 0, < 0) => "Third quadrant",
    (> 0, < 0) => "Fourth quadrant",
    (0, 0) => "Origin",
    (_, 0) => "X-axis",
    (0, _) => "Y-axis"
};
```

## Logical patterns

**Logical patterns** allow you to combine multiple conditions using logical operators like `and`, `or`, and `not`. This is useful for creating complex matching conditions.

```csharp
// 'and', 'or', and 'not' patterns (C# 9+)
if (person is { Age: > 20 and < 30, Name: "Alice" or "Bob" })
{
    Console.WriteLine(
        "Person is between 20-30 and named Alice or Bob");
}

// In switch expression
string CheckValue(int value) => value switch
{
    > 0 and < 10 => "Single digit positive",
    >= 10 and < 100 => "Double digit positive",
    < 0 and not -1 => "Negative, but not -1",
    0 or -1 => "Zero or negative one",
    _ => "Other"
};
```

## List patterns (C# 11+)

**List patterns** allow you to match against the structure of collections, making it easier to work with arrays and lists.

```csharp
// List pattern in C# 11
var numbers = new[] { 1, 2, 3, 4 };

bool IsFirstTwoPositive(int[] numbers) =>
    numbers is [> 0, > 0, ..];

string DescribeArray(int[] arr) => arr switch
{
    [] => "Empty array",
    [var single] => $"Single item: {single}",
    [var first, var second] => $"Two items: {first}, {second}",
    [var first, .. var middle, var last] =>
        $"Multiple items, starts with {first}, ends with {last}",
    _ => "Unknown pattern"
};
```

## Discard pattern

**Discard patterns (underscore `_`)** allow you to ignore specific values in a pattern match. This is useful when you only care about certain values and want to ignore the rest.

```csharp
// Discard pattern (underscore) to ignore values
string GetSign(int number) => number switch
{
    < 0 => "Negative",
    > 0 => "Positive",
    _ => "Zero"
};

// Multiple discards
(string, int) person = ("Alice", 30);
var (name, _) = person; // Discard the age
```

## Closed hierarchies and union types (C# 15)

Two C# 15 features make `switch` exhaustive without a `_` fallback arm. A **closed** class fixes the set of direct descendants at compile time (they must live in the same assembly), so the compiler knows when every case is covered. A **union** declares a type whose value is exactly one of several case types.

```csharp
double Area(Shape shape) => shape switch
{
    Circle(var r) => Math.PI * r * r,
    Square(var s) => s * s,
    // No warning and no default arm: the compiler knows these
    // are all the cases
};

// Implicit conversion from each case type
Pet pet = new Dog("Rex");

string name = pet switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    // Exhaustive: adding a case type breaks this switch
    Bird b => b.Name,
};

// Closed hierarchy: 'closed' implies abstract; derived types
// must be in this assembly
public closed record class Shape;
public record class Circle(double Radius) : Shape;
public record class Square(double Side) : Shape;

// Union type: a value that is a Cat, a Dog, or a Bird
public record class Cat(string Name);
public record class Dog(string Name);
public record class Bird(string Name);

public union Pet(Cat, Dog, Bird);
```

A class that derives from a closed class is not closed itself, so other assemblies can still derive from it. Mark those classes `closed` too if you want every `switch` to stay exhaustive all the way down.

A union has a few more rules:

```csharp
// Uses Pet and pet from the example above

// The compiler generates a struct with a Value property of
// type object?
Pet nobody = default;  // A default union holds null
string label = nobody switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    Bird b => b.Name,
    // Without this arm, null throws SwitchExpressionException
    null => "no pet",
};

// Type patterns test the contents, not the union itself
bool isRex = pet is Dog { Name: "Rex" };

// Case types can be any type: classes, structs, records,
// interfaces, primitives

// Value-type cases are boxed
public union IntOrString(int, string);

// A union can have a body, but no instance fields or
// auto-properties
public record class Meters(double Value);
public record class Feet(double Value);

public union Length(Meters, Feet)
{
    public double TotalMeters => this switch
    {
        Meters m => m.Value,
        Feet f => f.Value * 0.3048,
        null => throw new InvalidOperationException(
            "Length has no value"),
    };
}
```

Prefer a `null` arm over `_` or `var`. A catch-all arm hides the warning you want when someone adds a new case type. In .NET 11, `System.Text.Json` serializes a union as its active case, and `[JsonPolymorphic(InferClosedTypePolymorphism = true)]` finds the derived types of a closed class for you.

