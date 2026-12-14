# Classes and interfaces

Classes look almost the same in both languages. Two differences matter most. C# members are `private` unless you write `public`, and a C# class must name the interfaces it implements, because types match by name and not by shape.

## Classes

<div class="pair">

```ts title="TypeScript"
class Account {
  private balance = 0;

  constructor(public readonly owner: string) {}

  deposit(amount: number): void {
    this.balance += amount;
  }

  get total(): number {
    return this.balance;
  }
}

const account = new Account("Ana");
account.deposit(50);
console.log(account.total);
```

```csharp title="C#"
var account = new Account("Ana");
account.Deposit(50);
Console.WriteLine(account.Total);

public class Account(string owner)
{
    private decimal _balance;

    public string Owner { get; } = owner;

    public void Deposit(decimal amount) =>
        _balance += amount;

    public decimal Total => _balance;
}
```

</div>

- A primary constructor (`class Account(string owner)`, C# 12) is close to TypeScript parameter properties. Its parameters are not members, though. To make one visible outside the class, assign it to a property, as `Owner` does.
- `this.` is optional in C#. Private fields often start with `_` so you can tell them apart from parameters.
- Public methods and properties use PascalCase: `Deposit`, `Total`.

## Properties and fields

<div class="pair">

```ts title="TypeScript"
class Product {
  #price = 0;
  name = "";

  get price(): number {
    return this.#price;
  }

  set price(value: number) {
    if (value < 0) throw new RangeError("price");
    this.#price = value;
  }
}
```

```csharp title="C#"
public class Product
{
    public string Name { get; set; } = "";

    public decimal Price
    {
        get;
        set => field = value >= 0 ? value :
            throw new ArgumentOutOfRangeException(
                nameof(value));
    }
}
```

</div>

In C#, data that other code reads is a property, not a public field. `{ get; set; }` creates the hidden field for you. When a setter needs a check, the `field` keyword (C# 14) gives you that hidden field, so you don't have to declare one.

## Access modifiers

| TypeScript | C# |
|---|---|
| `public` (the default) | `public` |
| `private` or `#name` | `private` (the default for members) |
| `protected` | `protected` |
| Not exported from the module | `internal` (the default for types): visible only in the same project |
| `readonly` | `readonly` on a field, `{ get; }` or `{ get; init; }` on a property |

## Interfaces

<div class="pair">

```ts title="TypeScript"
interface Shape {
  area(): number;
}

// No "implements" needed: the shape matches
class Circle {
  constructor(private radius: number) {}

  area(): number {
    return Math.PI * this.radius ** 2;
  }
}

const shape: Shape = new Circle(2);
```

```csharp title="C#"
IShape shape = new Circle(2);

public interface IShape
{
    double Area();
}

// The class must name the interface
public class Circle(double radius) : IShape
{
    public double Area() =>
        Math.PI * radius * radius;
}
```

</div>

- Interface names start with `I` by convention.
- An interface can have a method with a body (C# 8+), which the classes get for free.
- An interface can't describe the shape of an object literal. For plain data, use a `record`, as shown in [Object shapes](01-types-and-variables.md#object-shapes-interfaces-and-records).

## Abstract classes and inheritance

<div class="pair">

```ts title="TypeScript"
abstract class Animal {
  constructor(protected name: string) {}

  abstract sound(): string;

  describe(): string {
    return `${this.name} says ${this.sound()}`;
  }
}

class Dog extends Animal {
  sound(): string {
    return "Woof";
  }
}

console.log(new Dog("Rex").describe());
```

```csharp title="C#"
Console.WriteLine(new Dog("Rex").Describe());

public abstract class Animal(string name)
{
    protected string Name { get; } = name;

    public abstract string Sound();

    public string Describe() =>
        $"{Name} says {Sound()}";
}

public class Dog(string name) : Animal(name)
{
    public override string Sound() => "Woof";
}
```

</div>

- In C#, a method can be overridden only if it is `virtual` or `abstract`, and the new version must say `override`. In TypeScript, every method can be overridden.
- `sealed` stops a class from being inherited.
- A class inherits from one base class and can implement many interfaces, the same as in TypeScript.

## Static members

<div class="pair">

```ts title="TypeScript"
class IdGenerator {
  private static next = 1;

  static create(): number {
    return IdGenerator.next++;
  }
}

const id = IdGenerator.create();
```

```csharp title="C#"
int id = IdGenerator.Create();

public static class IdGenerator
{
    private static int _next = 1;

    public static int Create() => _next++;
}
```

</div>

A `static class` has only static members, and you can't create an instance of it. C# has no functions outside a class, so a static class is the place for helper functions.

[Classes and inheritance](../14-classes-and-inheritance.md) has more on constructors, inheritance and operator overloading.
