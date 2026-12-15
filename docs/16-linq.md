<div id="linq"></div>

# LINQ (Language Integrated Query)

LINQ (Language Integrated Query) is a set of methods that filter, sort, group and transform collections, such as `Where`, `Select` and `GroupBy`. The same methods work on lists in memory and, through Entity Framework, on databases.

| Methods | Kind | What they do |
|---|---|---|
| `Where` | [Filtering](#filtering) | Keep the items that match a condition |
| `Select` | [Projection](#projection) | Turn each item into a new value |
| `OrderBy` `ThenBy` | [Ordering](#ordering) | Sort by a key, then by a second key |
| `Sum` `Max` `Average` | [Aggregation](#aggregation) | Turn all the items into one value |
| `Any` `All` `Contains` | [Quantifiers](#quantifiers) | Check the items and return a `bool` |
| `Take` `Skip` | [Partitioning](#partitioning) | Take or skip the first or the last items |
| `First` `Last` `Single` | [Element operations](#element-operations) | Return one item |
| `GroupBy` | [Grouping](#grouping) | Put the items with the same key in one group |
| `from` `where` `select` | [Query syntax](#query-syntax) | Another way to write the same calls |
| `Chunk` `MaxBy` `CountBy` | [Newer operators](#newer-linq-operators-net-6-to-net-11) | Added in .NET 6 to .NET 11 |

The examples on this page use this list:

```csharp
using System.Linq;

List<int> numbers = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
```

## Filtering

`Where` keeps only the items that match a condition.

```csharp
// [2, 4, 6, 8, 10]
var evens = numbers.Where(n => n % 2 == 0);
// [6, 7, 8, 9, 10]
var greaterThanFive = numbers.Where(n => n > 5);
```

## Projection

`Select` turns each item into a new value.

```csharp
// [2, 4, 6, 8, 10, 12, 14, 16, 18, 20]
var doubled = numbers.Select(n => n * 2);
var numberObjects = numbers
    .Select(n => new { Value = n, IsEven = n % 2 == 0 });
```

## Ordering

`OrderBy` sorts by a key, and `ThenBy` or `ThenByDescending` adds a second key.

```csharp
// [1, 2, 3, ...]
var ascending = numbers.OrderBy(n => n);

// [10, 9, 8, ...]
var descending = numbers.OrderByDescending(n => n);

// Multiple criteria
var complex = numbers
    .OrderBy(n => n % 3)
    .ThenByDescending(n => n);
```

## Aggregation

These methods turn the whole sequence into one value.

```csharp
int sum = numbers.Sum();                           // 55
int min = numbers.Min();                           // 1
int max = numbers.Max();                           // 10
double average = numbers.Average();                // 5.5
// Factorial of 10
int product = numbers.Aggregate((a, b) => a * b);  // 3628800
```

## Quantifiers

`All`, `Any` and `Contains` check the items and return a `bool`.

```csharp
bool allEven = numbers.All(n => n % 2 == 0);       // false
bool anyEven = numbers.Any(n => n % 2 == 0);       // true
bool containsSeven = numbers.Contains(7);          // true
```

## Partitioning

These methods take or skip items at the start or at the end of a sequence.

```csharp
var firstThree = numbers.Take(3);      // [1, 2, 3]
var skipFirstThree = numbers.Skip(3);  // [4, 5, 6, 7, 8, 9, 10]
var takeLast = numbers.TakeLast(2);    // [9, 10]
var skipLast = numbers.SkipLast(2);    // [1, 2, 3, 4, 5, 6, 7, 8]
```

## Element operations

These methods return one item instead of a sequence.

```csharp
int first = numbers.First();                       // 1
int firstEven = numbers.First(n => n % 2 == 0);    // 2
int lastOdd = numbers.Last(n => n % 2 != 0);       // 9
int single = numbers.Where(n => n == 5).Single();  // 5
```

## Grouping

`GroupBy` puts the items with the same key into one group.

```csharp
// Groups by remainder when divided by 3
var groups = numbers.GroupBy(n => n % 3);
foreach (var group in groups)
{
    Console.WriteLine(
        $"Remainder {group.Key}: {string.Join(", ", group)}");
}
```

## Query syntax

Query syntax is an alternative to method syntax, and the compiler turns it into the same method calls.

```csharp
var queryResult = from n in numbers
                  where n > 5
                  orderby n descending
                  select n * 2;
```

## Newer LINQ operators (.NET 6 to .NET 11)

These ship with the runtime, so what you can use depends on the target framework, not the C# version.

```csharp
var people = new List<Person> { /* ... */ };
var orders = new List<Order> { /* ... */ };

// .NET 6: Chunk, MinBy / MaxBy, DistinctBy, ExceptBy,
// IntersectBy, UnionBy, TryGetNonEnumeratedCount
var pages = numbers.Chunk(3);           // [[1,2,3],[4,5,6],...]
var oldest = people.MaxBy(p => p.Age);  // The Person, not the age
var uniqueByName = people.DistinctBy(p => p.Name);

// .NET 7: Order / OrderDescending for sequences that are
// their own key
var sorted = numbers.Order();  // Same as OrderBy(n => n)

// .NET 9: CountBy, AggregateBy, Index

// KeyValuePair<string, int> per key
var wordCounts = words.CountBy(w => w);
var scoreByCategory = items.AggregateBy(
    keySelector: i => i.Category,
    seed: 0,
    func: (total, i) => total + i.Score);
// (int Index, T Item) tuples
foreach (var (index, person) in people.Index())
    Console.WriteLine($"{index}: {person.Name}");

// .NET 10: LeftJoin / RightJoin, Shuffle, Sequence,
// InfiniteSequence

// Every person, order may be null
var withOrders = people.LeftJoin(orders,
    p => p.Id,
    o => o.CustomerId,
    (p, o) => new { p.Name, Total = o?.Total ?? 0m });

// Uniformly shuffled sequence
var randomOrder = numbers.Shuffle();

// 0, 2, 4, ... 100 (inclusive)
var evens = Enumerable.Sequence(0, 100, step: 2);

// 1, 2, 3, 4, 5 (start, step)
var ids = Enumerable.InfiniteSequence(1, 1).Take(5);

// .NET 11: FullJoin, and Join / GroupJoin / FullJoin overloads
// without a result selector (they return tuples)

// Keeps unmatched rows from both sides
foreach (var (person, order) in people.FullJoin(orders,
    p => p.Id,
    o => o.CustomerId))
    Console.WriteLine($"{person?.Name ?? "(no customer)"}: " +
        $"{order?.Total ?? 0m}");

// .NET 11: build an equality comparer from a key

// The key selector also gets null
var byName = EqualityComparer<Person>.Create(p => p?.Name);
var uniquePeople = people.Distinct(byName);
```

**Additional resources:**

- [LINQ (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/concepts/linq/)
- [System.Linq.Enumerable API, including LeftJoin, FullJoin, Shuffle, CountBy (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable)
- [IEnumerable and IQueryable](https://dotnettutorials.net/lesson/differences-between-ienumerable-and-iqueryable/)

