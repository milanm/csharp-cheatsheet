<div id="linq"></div>

# LINQ (Language Integrated Query)

LINQ (Language Integrated Query) is a set of methods that filter, sort, group and transform collections, such as `Where`, `Select` and `GroupBy`. The same methods work on lists in memory and, through Entity Framework, on databases.

```csharp
using System.Linq;

List<int> numbers = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };

// Filtering
var evens = numbers.Where(n => n % 2 == 0);        // [2, 4, 6, 8, 10]
var greaterThanFive = numbers.Where(n => n > 5);   // [6, 7, 8, 9, 10]

// Transformation
var doubled = numbers.Select(n => n * 2);          // [2, 4, 6, 8, 10, 12, 14, 16, 18, 20]
var numberObjects = numbers.Select(n => new { Value = n, IsEven = n % 2 == 0 });

// Ordering
var ascending = numbers.OrderBy(n => n);           // [1, 2, 3, ...]
var descending = numbers.OrderByDescending(n => n); // [10, 9, 8, ...]
var complex = numbers.OrderBy(n => n % 3).ThenByDescending(n => n); // Multiple criteria

// Aggregation
int sum = numbers.Sum();                           // 55
int min = numbers.Min();                           // 1
int max = numbers.Max();                           // 10
double average = numbers.Average();                // 5.5
int product = numbers.Aggregate((a, b) => a * b);  // 3628800 (factorial of 10)

// Quantifiers
bool allEven = numbers.All(n => n % 2 == 0);       // false
bool anyEven = numbers.Any(n => n % 2 == 0);       // true
bool containsSeven = numbers.Contains(7);          // true

// Partitioning
var firstThree = numbers.Take(3);                  // [1, 2, 3]
var skipFirstThree = numbers.Skip(3);              // [4, 5, 6, 7, 8, 9, 10]
var takeLast = numbers.TakeLast(2);                // [9, 10]
var skipLast = numbers.SkipLast(2);                // [1, 2, 3, 4, 5, 6, 7, 8]

// Element operations
int first = numbers.First();                       // 1
int firstEven = numbers.First(n => n % 2 == 0);    // 2
int lastOdd = numbers.Last(n => n % 2 != 0);       // 9
int single = numbers.Where(n => n == 5).Single();  // 5

// Grouping
var groups = numbers.GroupBy(n => n % 3);          // Groups by remainder when divided by 3
foreach (var group in groups)
{
    Console.WriteLine($"Remainder {group.Key}: {string.Join(", ", group)}");
}

// Query syntax (alternative to method syntax)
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

// .NET 6: Chunk, MinBy / MaxBy, DistinctBy, ExceptBy, IntersectBy, UnionBy, TryGetNonEnumeratedCount
var pages = numbers.Chunk(3);                                  // [[1,2,3],[4,5,6],...]
var oldest = people.MaxBy(p => p.Age);                         // The Person, not the age
var uniqueByName = people.DistinctBy(p => p.Name);

// .NET 7: Order / OrderDescending for sequences that are their own key
var sorted = numbers.Order();                                  // Same as OrderBy(n => n)

// .NET 9: CountBy, AggregateBy, Index
var wordCounts = words.CountBy(w => w);                        // KeyValuePair<string, int> per key
var scoreByCategory = items.AggregateBy(
    keySelector: i => i.Category,
    seed: 0,
    func: (total, i) => total + i.Score);
foreach (var (index, person) in people.Index())                // (int Index, T Item) tuples
    Console.WriteLine($"{index}: {person.Name}");

// .NET 10: LeftJoin / RightJoin, Shuffle, Sequence, InfiniteSequence
var withOrders = people.LeftJoin(orders,                       // Every person, order may be null
    p => p.Id,
    o => o.CustomerId,
    (p, o) => new { p.Name, Total = o?.Total ?? 0m });
var randomOrder = numbers.Shuffle();                           // Uniformly shuffled sequence
var evens = Enumerable.Sequence(0, 100, step: 2);              // 0, 2, 4, ... 100 (inclusive)
var ids = Enumerable.InfiniteSequence(1, 1).Take(5);           // 1, 2, 3, 4, 5 (start, step)

// .NET 11: FullJoin, and Join / GroupJoin / FullJoin overloads without a result selector (they return tuples)
foreach (var (person, order) in people.FullJoin(orders,       // Keeps unmatched rows from both sides
    p => p.Id,
    o => o.CustomerId))
    Console.WriteLine($"{person?.Name ?? "(no customer)"}: {order?.Total ?? 0m}");

// .NET 11: build an equality comparer from a key
var byName = EqualityComparer<Person>.Create(p => p?.Name);   // The key selector also gets null
var uniquePeople = people.Distinct(byName);
```

**Additional resources:**

- [LINQ (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/concepts/linq/)
- [System.Linq.Enumerable API, including LeftJoin, FullJoin, Shuffle, CountBy (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable)
- [IEnumerable and IQueryable](https://dotnettutorials.net/lesson/differences-between-ienumerable-and-iqueryable/)

