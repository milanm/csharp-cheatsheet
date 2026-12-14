<div id="generics"></div>

# Generics

Generics let you write a class or a method once and use it with many types, such as `List<int>` and `List<string>`. The compiler checks the types, and value types are stored as they are, without boxing (wrapping them in an object).

## Generic classes

```csharp
// Usage
var intRepo = new Repository<int>();
intRepo.Add(42);
int number = intRepo.Get(0);

public class Repository<T>
{
    private readonly List<T> _items = new();

    public void Add(T item) => _items.Add(item);
    public T Get(int index) => _items[index];
}
```

## Generic methods

```csharp
T Echo<T>(T input) => input;

// Usage - the type argument is usually inferred
string message = Echo("Hello");
int number = Echo(123);
```

## Constraints

Constraints limit which types can be used as type arguments, and in return let you call members of the constraint inside the generic code.

| Constraint | Meaning |
|---|---|
| `where T : struct` | Non-nullable value type |
| `where T : class` | Reference type (`class?` allows nullable) |
| `where T : notnull` | Non-nullable type, value or reference (C# 8+) |
| `where T : unmanaged` | Unmanaged value type, usable with pointers (C# 7.3+) |
| `where T : new()` | Has a public parameterless constructor (must be last) |
| `where T : BaseClass` | Derives from `BaseClass` |
| `where T : IInterface` | Implements `IInterface` |
| `where T : struct, Enum` | An enum type (C# 7.3+). `Enum` alone also allows `System.Enum` itself |
| `where T : Delegate` | A delegate type, such as `Action` or `Func<int>` (C# 7.3+) |
| `where T : U` | `T` derives from another type parameter `U` |
| `where T : allows ref struct` | `T` may be a ref struct such as `Span<T>` (C# 13+) |

```csharp
// Multiple constraints on multiple type parameters
TResult Convert<TSource, TResult>(TSource value)
    where TSource : notnull
    where TResult : class, new()
{
    var result = new TResult();   // new() lets you create a TResult
    return result;
}

public class EmployeeRepository<T> where T : Employee, new()
{
    public T Create() => new T();
}

public class Employee
{
    public string Name { get; set; } = "";
}
```

## Static abstract members and generic math (C# 11+)

Interfaces can declare `static abstract` and `static virtual` members. This lets a generic method call static members such as operators on `T`, which powers the generic math interfaces in `System.Numerics` (`INumber<T>`, `IAdditionOperators<T,T,T>`, and others).

```csharp
using System.Numerics;

// Works for int, double, decimal, BigInteger, or any type implementing INumber<T>
public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
{
    T total = T.Zero;                 // Static member accessed through the type parameter
    foreach (T value in values)
        total += value;
    return total;
}

// Your own interface with a static abstract member
public interface IShape<TSelf> where TSelf : IShape<TSelf>
{
    static abstract TSelf CreateDefault();
    static abstract TSelf operator *(TSelf shape, double scale);
}
```

**Additional resources**:

- [Generics (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/types/generics)
- [Constraints on type parameters (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/generics/constraints-on-type-parameters)
- [Generic math (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/generics/math)

