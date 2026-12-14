<div id="classes-and-inheritance"></div>

# Classes and inheritance

**Classes** are the foundation of object-oriented programming in C#, serving as blueprints for creating objects that encapsulate data and behavior. 

**Inheritance** is a powerful mechanism that enables code reuse and polymorphism by allowing classes to inherit attributes and methods from parent classes. 

Proper use of these features helps create maintainable, extensible code with clear hierarchies.

## Constructors and initialization

Constructors are special methods that initialize objects. They set initial state, enforce invariants, and can chain to other constructors to share initialization logic. Understanding constructor patterns is essential for creating maintainable class hierarchies.

```csharp
public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
    
    // Default constructor
    public Person()
    {
        Name = "Unknown";
        Age = 0;
    }
    
    // Parameterized constructor
    public Person(string name, int age)
    {
        Name = name;
        Age = age;
    }
    
    // Static constructor (called once before type is used)
    static Person()
    {
        Console.WriteLine("Person type initialized");
    }
}

// Constructor chaining
public class Employee : Person
{
    public string Department { get; set; }
    
    // Call the base class constructor
    public Employee(string name, int age, string department) 
        : base(name, age)
    {
        Department = department;
    }
    
    // Chain to another constructor in the same class
    public Employee(string name, int age)
        : this(name, age, "General")
    {
    }
}
```

## Primary constructors (C# 12+)

Primary constructors are a new feature in C# 12 that simplify class initialization by allowing constructor parameters to be defined directly in the class declaration. This reduces boilerplate code and makes the relationship between constructor parameters and class members more explicit.

```csharp
// Class with primary constructor
public class Person(string name, int age)
{
    // Properties initialized by primary constructor parameters
    public string Name { get; } = name;
    public int Age { get; } = age;
    
    // Use the properties here. Reading 'name' in a method would store it
    // a second time, in a hidden field (warning CS9124).
    public virtual string Introduce() => $"My name is {Name} and I'm {Age} years old";
    
    // Can still have additional constructors
    public Person(string name) : this(name, 0)
    {
        Console.WriteLine("Created a person with default age");
    }
}

// Inheritance with primary constructors
public class Employee(string name, int age, string department) : Person(name, age)
{
    public string Department { get; } = department;
    
    // Extends the base version
    public override string Introduce() => $"{base.Introduce()} working in {Department}";
}

// Usage
var alice = new Person("Alice", 30);
var bob = new Employee("Bob", 25, "Engineering");
```

Primary constructor parameters are not fields. If a member reads one, the compiler captures it in a hidden field, so assign it to a property or field when you need a stable, discoverable member. On `record` types the parameters become public properties instead.

## Inheritance

Inheritance allows a class (derived class) to inherit properties, methods, and events from another class (base class). This promotes code reuse and establishes an "is-a" relationship between classes. In C#, a class can inherit from only one base class but can implement multiple interfaces.

```csharp
// Base class
public class Animal
{
    public string Name { get; set; }
    
    public Animal(string name)
    {
        Name = name;
    }
    
    public virtual void MakeSound()
    {
        Console.WriteLine("Some generic animal sound");
    }
    
    // Non-overridable method
    public void Sleep()
    {
        Console.WriteLine($"{Name} is sleeping");
    }
}

// Derived class
public class Dog : Animal
{
    public string Breed { get; set; }
    
    public Dog(string name, string breed) : base(name)
    {
        Breed = breed;
    }
    
    // Override base class method
    public override void MakeSound()
    {
        Console.WriteLine("Woof!");
    }
    
    // New method
    public void Fetch()
    {
        Console.WriteLine($"{Name} is fetching the ball");
    }
}
```

## Abstract classes

Abstract classes serve as incomplete templates that cannot be instantiated directly but must be inherited by concrete classes. They're useful when you want to define common functionality while forcing derived classes to implement specific methods. An abstract class can have both abstract members (without implementation) and concrete members (with implementation).

```csharp
// Abstract class
public abstract class Shape
{
    // Abstract property (must be implemented)
    public abstract double Area { get; }
    
    // Abstract method (must be implemented)
    public abstract double Perimeter();
    
    // Concrete method
    public void PrintInfo()
    {
        Console.WriteLine($"Area: {Area}, Perimeter: {Perimeter()}");
    }
}

// Concrete implementation
public class Rectangle : Shape
{
    public double Width { get; set; }
    public double Height { get; set; }
    
    public Rectangle(double width, double height)
    {
        Width = width;
        Height = height;
    }
    
    public override double Area => Width * Height;
    
    public override double Perimeter() => 2 * (Width + Height);
}
```

## Sealed classes and members

Sealed classes prevent inheritance, making them useful for security-sensitive classes or when inheritance would break functionality. Sealed methods prevent further overriding in derived classes, ensuring that specific implementations remain unchanged throughout the inheritance chain.

```csharp
// Sealed class (cannot be inherited)
public sealed class Utility
{
    public static void DoSomething() { }
}

public class Base
{
    // Virtual method that can be overridden
    public virtual void Method1() { }
    
    // Virtual method that can be overridden
    public virtual void Method2() { }
}

public class Derived : Base
{
    public override void Method1() { }
    
    // Sealed method (can't be overridden further in inheritance chain)
    public sealed override void Method2() { }
}

public class Further : Derived
{
    public override void Method1() { } // OK
    // public override void Method2() { } // Error: cannot override sealed method
}
```

## Polymorphism

Polymorphism allows objects to be treated as instances of their parent class rather than their actual type. This enables more flexible and extensible code by letting you write methods that operate on base classes but respond differently based on the actual object type at runtime.

```csharp
// Base class reference can refer to derived class objects
Animal myPet = new Dog("Fido", "Beagle");
myPet.MakeSound(); // Outputs "Woof!"

// Array of base class can hold derived objects
Animal[] animals = new Animal[]
{
    new Dog("Fido", "Beagle"),
    new Cat("Whiskers"),
    new Rabbit("Hopper")
};

// Polymorphic behavior
foreach (Animal animal in animals)
{
    Console.WriteLine($"{animal.Name} says:");
    animal.MakeSound(); // Each animal makes its own sound
}

// Type checking and casting
if (animals[0] is Dog dog)
{
    dog.Fetch(); // Access Dog-specific method
}

// Explicit casting
Dog anotherDog = (Dog)animals[0];
```

## Operator overloading

Types can define how built-in operators behave on them. Operators are `public static` and usually come in pairs (`==` with `!=`, `<` with `>`). C# 14 adds **instance** compound assignment and increment operators, which let you mutate in place instead of allocating a new value for `a += b`.

```csharp
public struct Vector2(double x, double y)
{
    public double X { get; set; } = x;
    public double Y { get; set; } = y;

    // Binary operator (static, returns a new value)
    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2 operator *(Vector2 v, double k) => new(v.X * k, v.Y * k);

    // Unary operator
    public static Vector2 operator -(Vector2 v) => new(-v.X, -v.Y);

    // Comparison operators must be declared in pairs
    public static bool operator ==(Vector2 a, Vector2 b) => a.X == b.X && a.Y == b.Y;
    public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
    public override bool Equals(object? obj) => obj is Vector2 v && this == v;
    public override int GetHashCode() => HashCode.Combine(X, Y);

    // User-defined compound assignment (C# 14+): mutates 'this', returns void
    // Used for 'v += other' when the target is a variable; falls back to '+' otherwise
    public void operator +=(Vector2 other)
    {
        X += other.X;
        Y += other.Y;
    }

    // Instance increment (C# 14+)
    public void operator ++()
    {
        X++;
        Y++;
    }

    // Implicit and explicit conversions
    public static implicit operator Vector2((double X, double Y) t) => new(t.X, t.Y);
    public static explicit operator double(Vector2 v) => Math.Sqrt(v.X * v.X + v.Y * v.Y);
}

// Usage
Vector2 a = (1, 2);          // Implicit conversion from tuple
Vector2 b = new(3, 4);
Vector2 sum = a + b;         // (4, 6)
a += b;                      // Calls the instance operator +=, no new value allocated
double length = (double)b;   // 5
```

When designing class hierarchies, consider these guidelines:
- Use inheritance when there is a true "is-a" relationship between classes
- Prefer composition over inheritance for "has-a" relationships
- Use abstract classes when you want to provide common behavior with forced specialization
- Use sealed classes for security-sensitive code or to prevent unintended inheritance
- Implement interfaces for defining capabilities that can be shared across unrelated classes

**Additional resources:**

- [Classes and objects (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/classes)
- [Inheritance (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/object-oriented/inheritance)
- [Abstract classes and methods (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/abstract)
- [Primary constructors (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/tutorials/primary-constructors)
- [Operator overloading (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/operator-overloading)
- [C# object-oriented programming best practices (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/concepts/object-oriented-programming)


