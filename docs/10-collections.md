<div id="collections"></div>

# Collections

Collections in C# provide powerful ways to store, manage, and manipulate groups of related objects. The .NET framework offers various collection types optimized for different scenarios, from simple arrays to complex specialized collections. Choosing the right collection type is essential for writing efficient and maintainable code.

## Collection expressions (C# 12+)

Collection expressions are a concise way to initialize collections, introduced in C# 12. They provide a unified syntax for creating and initializing different collection types.

```csharp
// Creating collections with the new collection expressions syntax
int[] numbers = [1, 2, 3, 4, 5];                   // Array
List<string> names = ["Alice", "Bob", "Charlie"];  // List
HashSet<char> letters = ['a', 'b', 'c'];           // HashSet
Span<int> span = [1, 2, 3];                        // Span (stack-allocated when possible)
ReadOnlySpan<byte> bytes = [0x01, 0x02];
IEnumerable<int> sequence = [1, 2, 3];             // Interfaces work too
int[] empty = [];                                  // Empty collection

// Any type with a collection initializer (Add method) or a [CollectionBuilder] attribute works.
// A Dictionary<TKey, TValue> takes only an empty []. The [key: value] form
// (dictionary expressions) is still a proposal, so use a collection initializer.

// Spread operator - combining collections
int[] moreNumbers = [0, .. numbers, 6];     // [0, 1, 2, 3, 4, 5, 6]
string[] firstTwo = [.. names.Take(2)];     // ["Alice", "Bob"]
int[] copy = [.. numbers];                  // Shallow copy

// Collection expression arguments (C# 15)
// 'with(...)' must be the first element and passes constructor arguments.
// Not available for arrays or spans.
List<string> sized = [with(capacity: 100), .. names];
HashSet<string> ignoreCase = [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO"]; // 1 item
```

Collection expressions pair with **list patterns** for matching (see [List patterns](#list-patterns-c-110)):

```csharp
bool IsValidPoint(int[] point) => point is [var x, var y] && x >= 0 && y >= 0;
```

### First-class spans (C# 14+)

C# 14 adds implicit conversions between arrays, `Span<T>`, and `ReadOnlySpan<T>`, and lets span types act as extension method receivers and take part in generic type inference. In practice this means fewer `.AsSpan()` calls and many LINQ-style helpers working on spans without an allocation.

```csharp
int[] data = [3, 1, 2];
ReadOnlySpan<int> view = data;           // Array to ReadOnlySpan<T>, no copy
Span<int> writable = data;               // Array to Span<T>
ReadOnlySpan<int> readOnly = writable;   // Span<T> to ReadOnlySpan<T>

// Extension methods declared on spans now bind to arrays directly
int position = data.IndexOf(2);          // MemoryExtensions.IndexOf; before C# 14 this needed data.AsSpan()
```

Because the span conversions are now part of overload resolution, a call that used to pick a LINQ overload can bind to a `MemoryExtensions` overload instead. The behavior is the same in almost every case, but check the breaking-changes list when upgrading a library to C# 14.

## Arrays

Arrays are fixed-size collections of elements of the same type. They provide efficient random access but have a predetermined size that cannot change after creation.

```csharp
// Declaration and initialization
int[] numbers = new int[5];                      // Array of 5 integers with default values (0)
int[] initialized = new int[] { 1, 2, 3, 4, 5 }; // Initialized array
int[] shorthand = { 1, 2, 3, 4, 5 };             // Shorthand initialization
string[] names = { "Alice", "Bob", "Charlie" };

// Accessing elements
int firstNumber = numbers[0];                     // First element (zero-based indexing)
numbers[0] = 10;                                  // Assign value to first element

// Multi-dimensional arrays
int[,] matrix = new int[3, 3];                    // 3x3 2D array
matrix[0, 0] = 1;                                 // Assign to specific position
int[,] initialized2D = {                          // Initialize 2D array
    { 1, 2, 3 },
    { 4, 5, 6 },
    { 7, 8, 9 }
};

// Jagged arrays (arrays of arrays)
int[][] jagged = new int[3][];
jagged[0] = new int[] { 1, 2, 3 };
jagged[1] = new int[] { 4, 5 };
jagged[2] = new int[] { 6, 7, 8, 9 };

// Array properties and methods
int length = numbers.Length;                      // Number of elements
Array.Sort(numbers);                              // Sort array in-place
Array.Reverse(numbers);                           // Reverse array in-place
int index = Array.IndexOf(names, "Bob");          // Find index of element
bool exists = Array.Exists(numbers, n => n > 10); // Check if condition exists
```

## Indices and ranges (C# 8.0+)

The `^` operator counts from the end and the `..` operator slices. They work on arrays, strings, `Span<T>`, and any type with an `int Length`/`Count` and a `Slice(int, int)` method. Since .NET 8, `List<T>` has a `Slice` method too, so a range on a list returns a new list.

```csharp
int[] numbers = [10, 20, 30, 40, 50];

int last = numbers[^1];            // 50  (^1 is the last element, ^0 is one past the end)
int secondLast = numbers[^2];      // 40

int[] firstTwo = numbers[..2];     // [10, 20]  (end is exclusive)
int[] lastTwo = numbers[^2..];     // [40, 50]
int[] middle = numbers[1..^1];     // [20, 30, 40]
int[] all = numbers[..];           // Copy of the whole array

List<int> list = [10, 20, 30];
List<int> firstTwoItems = list[..2]; // [10, 20], a new list (.NET 8+)

// Index and Range are real types you can store and pass around
Index lastIndex = ^1;
Range firstHalf = ..(numbers.Length / 2);
int[] half = numbers[firstHalf];

string word = "cheatsheet";
string tail = word[^5..];          // "sheet"

// Implicit index access in object initializers (C# 13+)
public class TimerRemaining
{
    public int[] Buffer { get; set; } = new int[10];
}

var countdown = new TimerRemaining
{
    Buffer =
    {
        [^1] = 0,                  // Last slot
        [^2] = 1
    }
};
```

## Lists

Lists are dynamic arrays that can grow or shrink in size. They provide flexibility and are generally the go-to collection type for most scenarios when you need a sequence of elements.

```csharp
using System.Collections.Generic;

// Create a list
List<string> names = new List<string>();          // Empty list
List<int> numbers = new List<int> { 1, 2, 3 };    // Initialized list

// Add elements  
names.Add("Alice");                               // Add single element
names.AddRange(new[] { "Bob", "Charlie" });       // Add multiple elements

// Access elements
string first = names[0];                          // Access by index
names[0] = "Alicia";                              // Modify by index

// Remove elements
names.Remove("Bob");                              // Remove specific element
names.RemoveAt(0);                                // Remove element at index
names.RemoveAll(x => x.StartsWith("C"));          // Remove all that match condition
names.Clear();                                    // Remove all elements

// Search and query
bool contains = numbers.Contains(2);              // Check if contains value
int index = numbers.IndexOf(3);                   // Find index of element
List<int> filtered = numbers.FindAll(n => n > 1); // Find all matching elements
int found = numbers.Find(n => n > 2);             // Find first matching element

// Other operations
int count = numbers.Count;                       // Number of elements
numbers.Sort();                                  // Sort list in-place
numbers.Reverse();                               // Reverse list in-place
numbers.ForEach(n => Console.WriteLine(n));      // Perform action on each element
```

## Dictionary

Dictionaries store key-value pairs for fast lookups by key. They are essential when you need to quickly access values based on unique identifiers.

```csharp
using System.Collections.Generic;

// Create a dictionary
Dictionary<string, int> ages = new Dictionary<string, int>();
Dictionary<string, string> capitals = new Dictionary<string, string>
{
    { "USA", "Washington D.C." },
    { "UK", "London" }
};

// Index initializer, the other syntax (one initializer can't mix the two)
var moreCapitals = new Dictionary<string, string>
{
    ["France"] = "Paris",
    ["Japan"] = "Tokyo"
};

// Add entries
ages.Add("Alice", 30);
ages["Bob"] = 25;                     // Add or update using indexer

// Access values
int aliceAge = ages["Alice"];         // Access by key (throws if not found)
bool success = ages.TryGetValue("Charlie", out int charlieAge); // Safe access

// Check existence
bool containsKey = ages.ContainsKey("Alice");
bool containsValue = ages.ContainsValue(25);

// Remove entries
bool removed = ages.Remove("Bob");

// Iterate through dictionary
foreach (KeyValuePair<string, int> pair in ages)
{
    Console.WriteLine($"{pair.Key}: {pair.Value}");
}

// Or using deconstruction (C# 7.0+)
foreach (var (name, age) in ages)
{
    Console.WriteLine($"{name}: {age}");
}
```

## HashSet

HashSets store unique elements with fast lookup, insertion, and deletion. They're ideal for maintaining collections of unique items or performing set operations.

```csharp
using System.Collections.Generic;

// Create a HashSet
HashSet<int> uniqueNumbers = new HashSet<int>();
HashSet<string> fruits = new HashSet<string> { "Apple", "Banana", "Orange" };

// Add elements
uniqueNumbers.Add(1);                 // Returns true if added
uniqueNumbers.Add(1);                 // Returns false (already exists)
uniqueNumbers.UnionWith(new[] { 2, 3, 4 }); // Add multiple elements

// Check membership
bool contains = fruits.Contains("Apple"); // Fast lookup

// Remove elements
bool removed = fruits.Remove("Banana");

// Set operations
HashSet<int> setA = new HashSet<int> { 1, 2, 3 };
HashSet<int> setB = new HashSet<int> { 3, 4, 5 };

// Each method changes the set it is called on, so start from a copy
var unionSet = new HashSet<int>(setA);   // Not "union": that word starts a union type in C# 15
unionSet.UnionWith(setB);             // Union: { 1, 2, 3, 4, 5 }

var intersection = new HashSet<int>(setA);
intersection.IntersectWith(setB);     // Intersection: { 3 }

var difference = new HashSet<int>(setA);
difference.ExceptWith(setB);          // Difference: { 1, 2 }

var symmetric = new HashSet<int>(setA);
symmetric.SymmetricExceptWith(setB);  // Symmetric difference: { 1, 2, 4, 5 }

bool isSubset = setA.IsSubsetOf(setB);
bool isSuperset = setA.IsSupersetOf(setB);
```

## Queue and stack

Queues (FIFO - first in, first out) and Stacks (LIFO - last in, first out) are specialized collections that support specific access patterns common in many algorithms and data processing scenarios.

```csharp
using System.Collections.Generic;

// Queue (First In, First Out)
Queue<string> queue = new Queue<string>();
queue.Enqueue("First");               // Add to end
queue.Enqueue("Second");
queue.Enqueue("Third");

string next = queue.Peek();           // View next item without removing
string dequeued = queue.Dequeue();    // Remove and return next item
int count = queue.Count;              // Number of items
bool contains = queue.Contains("Second");

// Stack (Last In, First Out)
Stack<int> stack = new Stack<int>();
stack.Push(1);                        // Add to top
stack.Push(2);
stack.Push(3);

int top = stack.Peek();               // View top item without removing
int popped = stack.Pop();             // Remove and return top item
int stackCount = stack.Count;         // Number of items
bool stackContains = stack.Contains(2);
```

## LINQ (Language Integrated Query)

LINQ provides powerful query capabilities for collections, making it easier to filter, transform, and aggregate data. It brings database-like query operations to in-memory collections.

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

### Newer LINQ operators (.NET 6 to .NET 11)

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

- [Collections overview (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/collections/)
- [Collection expressions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)
- [Indices and ranges (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators#indices-and-ranges)
- [LINQ (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/concepts/linq/)
- [System.Linq.Enumerable API, including LeftJoin, FullJoin, Shuffle, CountBy (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.linq.enumerable)
- [IEnumerable and IQueryable](https://dotnettutorials.net/lesson/differences-between-ienumerable-and-iqueryable/)
- [Choosing a collection type (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/collections/selecting-a-collection-class)
- [System.Collections.Generic Namespace (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic)

