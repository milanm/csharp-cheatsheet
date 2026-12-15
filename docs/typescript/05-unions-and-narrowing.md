# Unions and narrowing

C# had no union types until C# 15. Now it has two features for them: `union` types and `closed` class hierarchies. Both work with `switch` expressions, and the compiler tells you when a case is missing.

## A value of one of several types

<div class="pair">

```ts title="TypeScript"
type Id = string | number;

function describe(id: Id): string {
  return typeof id === "string"
    ? `name ${id}`
    : `number ${id}`;
}

describe("ana");
describe(42);
```

```csharp title="C#"
Describe("ana");                // Converts to Id
Describe(42);

string Describe(Id id) => id switch
{
    string s => $"name {s}",
    int n => $"number {n}",
};

public union Id(string, int);   // C# 15
```

</div>

Each case type converts to the union on its own, so you pass a `string` or an `int` directly. The patterns in the `switch` test the value inside the union. A `default` union holds `null`, and this `switch` throws `SwitchExpressionException` for it. [Closed hierarchies and union types](../17-pattern-matching.md#closed-hierarchies-and-union-types-c-15) shows how to handle that case.

## Discriminated unions

<div class="pair">

```ts title="TypeScript"
type Shape =
  | { kind: "circle"; radius: number }
  | { kind: "square"; side: number };

function area(shape: Shape): number {
  switch (shape.kind) {
    case "circle":
      return Math.PI * shape.radius ** 2;
    case "square":
      return shape.side ** 2;
  }
}
```

```csharp title="C#"
Console.WriteLine(Area(new Square(2)));   // 4

double Area(Shape shape) => shape switch
{
    Circle c => Math.PI * c.Radius * c.Radius,
    Square s => s.Side * s.Side,
};

public record Circle(double Radius);
public record Square(double Side);
public union Shape(Circle, Square);       // C# 15
```

</div>

C# needs no `kind` field. Each case is its own type, and the `switch` matches on the type.

## Closed hierarchies

When you design the cases together and want them to share members, use a `closed` base record instead of a union.

<div class="pair">

```ts title="TypeScript"
abstract class Shape {
  abstract area(): number;
}

class Circle extends Shape {
  constructor(public radius: number) { super(); }
  area() { return Math.PI * this.radius ** 2; }
}

class Square extends Shape {
  constructor(public side: number) { super(); }
  area() { return this.side ** 2; }
}
```

```csharp title="C#"
double Area(Shape shape) => shape switch
{
    Circle c => Math.PI * c.Radius * c.Radius,
    Square s => s.Side * s.Side,
};

public closed record Shape;            // C# 15
public record Circle(double Radius) : Shape;
public record Square(double Side) : Shape;
```

</div>

`closed` means that every direct subclass must live in the same assembly. That fixed list is what lets the compiler check the `switch`. TypeScript has no way to close a class hierarchy, so adding a `Triangle` there breaks nothing at compile time. In C#, every `switch` expression over `Shape` without a `Triangle` arm gets a warning.

Use a **union** when the case types already exist or have nothing in common, such as `string` and `int` or types from a library. Use a **closed hierarchy** when you own all the cases and want a shared base type. See [Closed hierarchies and union types](../17-pattern-matching.md#closed-hierarchies-and-union-types-c-15).

## Exhaustiveness checks

<div class="pair">

```ts title="TypeScript"
function area(shape: Shape): number {
  switch (shape.kind) {
    case "circle":
      return Math.PI * shape.radius ** 2;
    default: {
      // Error: the "square" case is missing
      const missing: never = shape;
      throw new Error(`Unknown shape ${missing}`);
    }
  }
}
```

```csharp title="C#"
// Warning CS8509: the switch expression
// does not handle all possible values.
double Area(Shape shape) => shape switch
{
    Circle c => Math.PI * c.Radius * c.Radius,
};
```

</div>

You don't need the `never` trick in C#. The compiler checks every `switch` expression and warns when a case is missing. Turn on `<TreatWarningsAsErrors>` to make that a build error. Don't add a `_ =>` catch-all arm, because it hides the warning you want when someone adds a new case.

## Narrowing with patterns

<div class="pair">

```ts title="TypeScript"
if (shape.kind === "circle" &&
    shape.radius > 10) {
  console.log(`Big circle: ${shape.radius}`);
}

if (value instanceof Date) {
  console.log(value.getFullYear());
}
```

```csharp title="C#"
if (shape is Circle { Radius: > 10 } big)
{
    Console.WriteLine(
        $"Big circle: {big.Radius}");
}

if (value is DateTime date)
{
    Console.WriteLine(date.Year);
}
```

</div>

`is` checks the type, checks properties, and gives you a typed variable in one step. See [Pattern matching](../17-pattern-matching.md).

## String literal types

<div class="pair">

```ts title="TypeScript"
type LogLevel = "debug" | "info" | "error";

function log(level: LogLevel, message: string) {
  // ...
}

log("info", "Started");
```

```csharp title="C#"
Log(LogLevel.Info, "Started");

void Log(LogLevel level, string message)
{
    // ...
}

public enum LogLevel { Debug, Info, Error }
```

</div>

C# has no literal types, so a fixed set of names becomes an `enum`. A `switch` over an enum is not checked as strictly as a union, because any `int` can be cast to an enum.

## Result types instead of exceptions

<div class="pair">

```ts title="TypeScript"
type Result<T> =
  | { ok: true; value: T }
  | { ok: false; error: string };

const result = parseAge(input);
if (result.ok) {
  console.log(result.value);
} else {
  console.log(result.error);
}
```

```csharp title="C#"
Result<int> result = ParseAge(input);
var message = result switch
{
    Ok<int> ok => $"Age {ok.Value}",
    Failure f => f.Error,
};

public record Ok<T>(T Value);
public record Failure(string Error);
public union Result<T>(Ok<T>, Failure);   // C# 15
```

</div>
