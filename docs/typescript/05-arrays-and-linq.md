# Arrays and LINQ

The array methods you use in TypeScript have LINQ versions in C#, with different names. The bigger difference is that LINQ is lazy. A JavaScript `filter` builds a new array right away, while a LINQ `Where` runs only when you read the result.

## A typical chain

<div class="pair">

```ts title="TypeScript"
const names = users
  .filter(u => u.active)
  .sort((a, b) => a.name.localeCompare(b.name))
  .map(u => u.name);
```

```csharp title="C#"
var names = users
    .Where(u => u.Active)
    .OrderBy(u => u.Name)
    .Select(u => u.Name)
    .ToList();               // Runs the query here
```

</div>

Without `ToList()` or `ToArray()`, `names` holds only the query. Each `foreach` over it runs the whole chain again. `OrderBy` gives you a new sequence. JavaScript's `sort` changes the array itself.

## Method names

| TypeScript | C# LINQ | Notes |
|---|---|---|
| `map` | `Select` | |
| `filter` | `Where` | |
| `reduce` | `Aggregate` | Use `Sum`, `Min`, `Max`, `Average` when they fit |
| `find` | `FirstOrDefault` | Returns `null`, or `0` for numbers, when nothing matches |
| `findIndex` | `FindIndex` | A method on `List<T>`, not LINQ |
| `some` | `Any` | |
| `every` | `All` | |
| `includes` | `Contains` | |
| `flatMap` | `SelectMany` | |
| `sort` / `toSorted` | `OrderBy`, `ThenBy` | `list.Sort()` sorts in place |
| `slice(0, 3)` | `Take(3)` | `Take` returns fewer items when the list is short. A range, `items[..3]`, throws |
| `at(-1)` | `[^1]` | Throws on an empty array, where `at(-1)` returns `undefined` |
| `concat` / `[...a, ...b]` | `Concat` / `[.. a, .. b]` | |
| `join(", ")` | `string.Join(", ", items)` | |
| `length` | `Length` / `Count` | `Length` on arrays, `Count` on lists |
| `forEach` | `foreach` loop | LINQ has no `ForEach` on purpose |
| `Object.groupBy` | `GroupBy` | |
| `new Set(items)` | `Distinct()` / `ToHashSet()` | |

## Grouping and counting

<div class="pair">

```ts title="TypeScript"
const byCountry = Object.groupBy(users, u => u.country);  // ES2024

const counts = new Map<string, number>();
for (const word of words) {
  counts.set(word, (counts.get(word) ?? 0) + 1);
}
```

```csharp title="C#"
var byCountry = users
    .GroupBy(u => u.Country)
    .ToDictionary(g => g.Key, g => g.ToList());

var counts = words.CountBy(w => w)   // .NET 9+
    .ToDictionary();
```

</div>

## Map and Set

<div class="pair">

```ts title="TypeScript"
const ages = new Map<string, number>();
ages.set("Ana", 30);

const age = ages.get("Bob") ?? 0;   // undefined when missing
const known = ages.has("Ana");

const tags = new Set(["c#", "ts"]);
tags.add("rust");
```

```csharp title="C#"
var ages = new Dictionary<string, int>();
ages["Ana"] = 30;

var age = ages.GetValueOrDefault("Bob");   // 0 when missing
var known = ages.ContainsKey("Ana");

var tags = new HashSet<string> { "c#", "ts" };
tags.Add("rust");
```

</div>

In C#, `ages["Bob"]` throws an exception when the key is missing. Use `TryGetValue` or `GetValueOrDefault` when a key can be missing:

```csharp
if (ages.TryGetValue("Bob", out var bobAge))
{
    Console.WriteLine(bobAge);
}
```

## Spread and destructuring

<div class="pair">

```ts title="TypeScript"
const all = [...first, ...second];
const [head, ...rest] = all;

const { name, age } = user;
const [x, y] = point;
```

```csharp title="C#"
int[] all = [.. first, .. second];   // C# 12+
if (all is [var head, .. var rest])  // List pattern, C# 11+
{
    Console.WriteLine($"{head}, then {rest.Length} more");
}

var (name, age) = user;     // Records and tuples deconstruct
var (x, y) = point;
```

</div>

This works on tuples, positional records, and any type with a `Deconstruct` method. See [Collection expressions](../10-collections.md#collection-expressions-c-12) and [List patterns](../11-pattern-matching.md#list-patterns-c-110).

## Arrays and lists

A TypeScript array grows and shrinks. A C# array has a fixed length. Use `List<T>` when you need `push` or `splice`. In C#, these are `Add`, `Insert`, and `RemoveAt`.

<div class="pair">

```ts title="TypeScript"
const items: string[] = [];
items.push("a");
items.splice(0, 1);
```

```csharp title="C#"
List<string> items = [];
items.Add("a");
items.RemoveAt(0);
```

</div>

The [LINQ](../10-collections.md#linq-language-integrated-query) section has more methods, such as `LeftJoin` and `FullJoin`.
