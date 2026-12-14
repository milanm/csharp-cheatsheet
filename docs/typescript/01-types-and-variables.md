# Types and variables

C# checks types like TypeScript in strict mode, but the types stay in the compiled program. Most of the syntax will look familiar. The surprises are numbers, constants, and how C# decides that two types are the same.

## Variables

<div class="pair">

```ts title="TypeScript"
let count = 0;           // Inferred as number
const name = "Ana";      // Can't be reassigned
let total: number = 10.5;
```

```csharp title="C#"
var count = 0;                // Inferred as int
const string Name = "Ana";    // Compile-time constant only
double total = 10.5;
```

</div>

C# `const` works only for values the compiler knows: numbers, strings, `bool`, and enums. For a value computed at run time, use a `readonly` field. C# has no read-only local variables, so a local `var` can always be reassigned.

## Numbers

<div class="pair">

```ts title="TypeScript"
const half = 7 / 2;        // 3.5
const sum = 0.1 + 0.2;     // 0.30000000000000004
const big = 2n ** 64n;     // bigint
```

```csharp title="C#"
using System.Numerics;

int half = 7 / 2;               // 3, integer division
double exact = 7 / 2.0;         // 3.5
decimal sum = 0.1m + 0.2m;      // 0.3, use decimal for money
var big = BigInteger.Pow(2, 64);
```

</div>

Use `int` or `long` for whole numbers, `double` for measurements, and `decimal` for money. At run time, `int` math overflows silently unless you use a `checked` block. The compiler already rejects a constant expression that overflows. See [Basic types and literals](../03-basic-types-and-literals.md).

## Strings

<div class="pair">

```ts title="TypeScript"
const greeting = `Hello, ${name}! You have ${count} messages.`;
const json = `{
  "name": "${name}"
}`;
```

```csharp title="C#"
var greeting = $"Hello, {Name}! You have {count} messages.";
var json = $$"""
    {
      "name": "{{Name}}"
    }
    """;
```

</div>

A raw string literal (`"""`) keeps quotes and line breaks as written. With `$$`, a single `{` stays a literal brace and `{{ }}` marks a value. See [Strings](../02-strings.md).

## Object shapes: interfaces and records

<div class="pair">

```ts title="TypeScript"
interface Point {
  x: number;
  y: number;
}

const p: Point = { x: 1, y: 2 };   // Any object with this shape fits
const moved = { ...p, x: 5 };      // Copy with one change
```

```csharp title="C#"
var p = new Point(1, 2);           // Only a Point is a Point
var moved = p with { X = 5 };      // Copy with one change

public record Point(int X, int Y);
```

</div>

A record gives you a constructor, read-only properties, value equality, and a readable `ToString()` in one line. For data you pass around, a record is the closest match to a TypeScript interface. `with` copies only the top level, so nested objects, such as a list, are shared by both copies. Use a C# `interface` when you want a contract that several classes implement. See [Records](../08-data-types.md#records-c-90).

<div class="pair">

```ts title="TypeScript"
interface Shape {
  area(): number;
}

class Circle {
  constructor(public radius: number) {}
  area() { return Math.PI * this.radius ** 2; }
}

const shape: Shape = new Circle(2);  // OK: same shape
```

```csharp title="C#"
IShape shape = new Circle(2);

public interface IShape
{
    double Area();
}

public class Circle(double radius) : IShape   // Must say it
{
    public double Area() => Math.PI * radius * radius;
}
```

</div>

## Small objects without a type

<div class="pair">

```ts title="TypeScript"
const user = { name: "Ana", age: 30 };
const pair: [string, number] = ["Ana", 30];
```

```csharp title="C#"
var user = new { Name = "Ana", Age = 30 };   // Anonymous type
(string Name, int Age) pair = ("Ana", 30);    // Tuple
```

</div>

Anonymous types are read-only. You can't write their type name, so they don't fit in a method signature. Tuples can go in and out of methods, so use them for small return values. For anything with a name in your domain, create a record.

## Type aliases

<div class="pair">

```ts title="TypeScript"
type UserId = string;
type Point3D = [number, number, number];
```

```csharp title="C#"
using UserId = string;                       // C# 12+
using Point3D = (double X, double Y, double Z);
```

</div>

Both aliases are only other names, so a `UserId` is still a `string`. To make the compiler reject a plain string where a user ID is expected, wrap it in its own type, such as `readonly record struct UserId(string Value);`.

## any and unknown

<div class="pair">

```ts title="TypeScript"
let value: unknown = JSON.parse(text);
if (typeof value === "string") {
  console.log(value.toUpperCase());
}
```

```csharp title="C#"
object value = GetValue();
if (value is string text)
{
    Console.WriteLine(text.ToUpper());
}
```

</div>

`object` is the closest match to `unknown`, because you must check the type before you use it. C# also has `dynamic`, which turns off checks like `any`. Avoid it outside of interop code.

## Enums

<div class="pair">

```ts title="TypeScript"
type Status = "active" | "blocked";
const status: Status = "active";
```

```csharp title="C#"
var status = Status.Active;

public enum Status { Active, Blocked }
```

</div>

C# has no string literal types, so an enum is the usual replacement. An enum is a named `int`, and any `int` can be cast to it, so check values that come from outside with `Enum.IsDefined`. See [Enums](../08-data-types.md#enums).
