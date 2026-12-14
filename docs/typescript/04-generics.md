# Generics

Generics use the same angle brackets in both languages. In TypeScript they exist only while you compile, and in C# they also exist at run time. C# has no type-level programming, so `keyof`, mapped types and conditional types have no direct match.

## Generic functions

<div class="pair">

```ts title="TypeScript"
function firstOrUndefined<T>(
  items: T[]
): T | undefined {
  return items[0];
}

// number | undefined
const n = firstOrUndefined([1, 2, 3]);
// string | undefined
const s = firstOrUndefined(["a"]);
```

```csharp title="C#"
int? n = FirstOrNull([1, 2, 3]);
string? s = FirstOrNull(["a"]);

T? FirstOrNull<T>(List<T> items) =>
    items.Count > 0 ? items[0] : default;
```

</div>

The compiler infers `T` from the arguments in both languages. Watch one detail. For a type parameter without a constraint, `T?` means "nullable" only for reference types. For an `int`, `FirstOrNull` returns `0` for an empty list, not `null`, and the `int?` on the left only hides that. LINQ `FirstOrDefault` works the same way.

## Constraints

<div class="pair">

```ts title="TypeScript"
function longest<T extends { length: number }>(
  a: T,
  b: T
): T {
  return a.length >= b.length ? a : b;
}

longest("abc", "de");
longest([1, 2], [3]);
```

```csharp title="C#"
var longer =
    Longest(new Name("Ana"), new Name("Milan"));

T Longest<T>(T a, T b) where T : IHasLength =>
    a.Length >= b.Length ? a : b;

public interface IHasLength
{
    int Length { get; }
}

public record Name(string Value) : IHasLength
{
    public int Length => Value.Length;
}
```

</div>

A C# constraint names a base class or an interface, not a shape. `string` and arrays have a `Length`, but they don't implement your `IHasLength`, so they don't fit. Other common constraints are `class`, `struct`, `notnull` and `new()`. [Constraints](../13-generics.md#constraints) lists them all.

## Generic classes

<div class="pair">

```ts title="TypeScript"
class Cache<T> {
  private items = new Map<string, T>();

  get(key: string): T | undefined {
    return this.items.get(key);
  }

  set(key: string, value: T): void {
    this.items.set(key, value);
  }
}

const prices = new Cache<number>();
```

```csharp title="C#"
var prices = new Cache<decimal>();

public class Cache<T>
{
    private readonly Dictionary<string, T> _items
        = [];

    public T? Get(string key) =>
        _items.GetValueOrDefault(key);

    public void Set(string key, T value) =>
        _items[key] = value;
}
```

</div>

C# has no default type arguments such as `class Cache<T = string>`. Use two classes instead, such as `Cache<T>` and a `Cache : Cache<string>`, or pass the type every time.

## No keyof, mapped or conditional types

<div class="pair">

```ts title="TypeScript"
interface User {
  id: string;
  name: string;
}

type UserKey = keyof User;  // "id" | "name"
type FrozenUser = Readonly<User>;
type UserPatch = Partial<User>;

const key: UserKey = "name";
```

```csharp title="C#"
var user = new User("1", "Ana");

// Checked by the compiler
string key = nameof(User.Name);  // "Name"
// A changed copy
var renamed = user with { Name = "Milan" };

// A record is read-only by default, close to
// Readonly<User>
public record User(string Id, string Name);
```

</div>

C# types can't be computed from other types. For the usual cases there are other tools:

- `nameof` gives a member's name as a string that the compiler checks.
- A `record` with `with` replaces most uses of `Readonly<T>` and `Partial<T>` plus spread.
- An `Expression<Func<User, object>>` parameter lets a caller pick a property, as in `OrderBy(u => u.Name)`.
- A source generator writes C# code from your types at build time, when you need many similar types.

## Generics exist at run time

<div class="pair">

```ts title="TypeScript"
// T is gone at run time, so the caller passes a
// check for one item
function isArrayOf<T>(
  value: unknown,
  isItem: (item: unknown) => item is T
): value is T[] {
  return Array.isArray(value) &&
    value.every(isItem);
}

const isText = (x: unknown): x is string =>
  typeof x === "string";
isArrayOf(["Ana"], isText);   // true
isArrayOf([42], isText);      // false
```

```csharp title="C#"
bool isIntList =
    IsListOf<int>(new List<int>());     // true
bool isTextList =
    IsListOf<string>(new List<int>());  // false

bool IsListOf<T>(object value) =>
    value is List<T>;
// "List`1"
Console.WriteLine(typeof(List<int>).Name);
```

</div>

Because the type argument is real, `List<int>` and `List<string>` are different types while the program runs. `is`, `typeof(T)` and reflection see the type argument.

[Generics](../13-generics.md) has more on generic methods, constraints and generic math.
