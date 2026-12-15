<div id="collections"></div>

# Collections

Collections hold groups of items. An array has a fixed length, `List<T>` grows as you add items, `Dictionary<TKey, TValue>` finds a value by its key, and `HashSet<T>` keeps each item once. Pick the collection by how you will look up the items.

| Collection | Use it when |
|---|---|
| [`T[]`](#arrays) | The number of items is fixed |
| [`List<T>`](#lists) | Items come and go. This is the usual choice |
| [`Dictionary<TKey, TValue>`](#dictionary) | You look up a value by its key, with `TryGetValue` or `[key]` |
| [`HashSet<T>`](#hashset) | Each item may appear only once, and `Contains` must be fast |
| [`Queue<T>`](#queue-and-stack) | Items come out in the order they went in: `Enqueue`, `Dequeue` |
| [`Stack<T>`](#queue-and-stack) | The newest item comes out first: `Push`, `Pop` |

## Collection expressions (C# 12+)

Collection expressions are a concise way to initialize collections, introduced in C# 12. They provide a unified syntax for creating and initializing different collection types.

```csharp
// Creating collections with the new collection expressions syntax
int[] numbers = [1, 2, 3, 4, 5];                   // Array
List<string> names = ["Alice", "Bob", "Charlie"];  // List
HashSet<char> letters = ['a', 'b', 'c'];           // HashSet
// Span (stack-allocated when possible)
Span<int> span = [1, 2, 3];
ReadOnlySpan<byte> bytes = [0x01, 0x02];
IEnumerable<int> sequence = [1, 2, 3];  // Interfaces work too
int[] empty = [];                       // Empty collection

// Any type with a collection initializer (Add method) or a
// [CollectionBuilder] attribute works.
// A Dictionary<TKey, TValue> takes only an empty []. The
// [key: value] form (dictionary expressions) is still a
// proposal, so use a collection initializer.

// Spread operator - combining collections
int[] moreNumbers = [0, .. numbers, 6];  // [0, 1, 2, 3, 4, 5, 6]
string[] firstTwo = [.. names.Take(2)];  // ["Alice", "Bob"]
int[] copy = [.. numbers];               // Shallow copy

// Collection expression arguments (C# 15)
// 'with(...)' must be the first element and passes
// constructor arguments. Not available for arrays or spans.
List<string> sized = [with(capacity: 100), .. names];
// 1 item
HashSet<string> ignoreCase =
    [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO"];
```

Collection expressions pair with **list patterns** for matching (see [List patterns](#list-patterns-c-11)):

```csharp
bool IsValidPoint(int[] point) =>
    point is [var x, var y] && x >= 0 && y >= 0;
```

### First-class spans (C# 14+)

C# 14 adds implicit conversions between arrays, `Span<T>`, and `ReadOnlySpan<T>`, and lets span types act as extension method receivers and take part in generic type inference. In practice this means fewer `.AsSpan()` calls and many LINQ-style helpers working on spans without an allocation.

```csharp
int[] data = [3, 1, 2];
// Array to ReadOnlySpan<T>, no copy
ReadOnlySpan<int> view = data;

// Array to Span<T>
Span<int> writable = data;

// Span<T> to ReadOnlySpan<T>
ReadOnlySpan<int> readOnly = writable;

// Extension methods declared on spans now bind to arrays directly

// Before C# 14 this needed data.AsSpan()
int position = data.IndexOf(2);  // MemoryExtensions.IndexOf
```

Because the span conversions are now part of overload resolution, a call that used to pick a LINQ overload can bind to a `MemoryExtensions` overload instead. The behavior is the same in almost every case, but check the breaking-changes list when upgrading a library to C# 14.

## Arrays

Arrays are fixed-size collections of elements of the same type. They provide efficient random access but have a predetermined size that cannot change after creation.

```csharp
// Declaration and initialization

// Array of 5 integers with default values (0)
int[] numbers = new int[5];

// Initialized array
int[] initialized = new int[] { 1, 2, 3, 4, 5 };

// Shorthand initialization
int[] shorthand = { 1, 2, 3, 4, 5 };
string[] names = { "Alice", "Bob", "Charlie" };

// Accessing elements

// First element (zero-based indexing)
int firstNumber = numbers[0];
// Assign value to first element
numbers[0] = 10;

// Multi-dimensional arrays
int[,] matrix = new int[3, 3];  // 3x3 2D array
matrix[0, 0] = 1;               // Assign to specific position
int[,] initialized2D = {        // Initialize 2D array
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
int length = numbers.Length;             // Number of elements
Array.Sort(numbers);                     // Sort array in-place
Array.Reverse(numbers);                  // Reverse array in-place
int index = Array.IndexOf(names, "Bob"); // Find index of element
// Check if condition exists
bool exists = Array.Exists(numbers, n => n > 10);
```

## Indices and ranges (C# 8+)

The `^` operator counts from the end and the `..` operator slices. They work on arrays, strings, `Span<T>`, and any type with an `int Length`/`Count` and a `Slice(int, int)` method. Since .NET 8, `List<T>` has a `Slice` method too, so a range on a list returns a new list.

```csharp
int[] numbers = [10, 20, 30, 40, 50];

// ^1 is the last element, ^0 is one past the end
int last = numbers[^1];            // 50
int secondLast = numbers[^2];      // 40

int[] firstTwo = numbers[..2];     // [10, 20]  (end is exclusive)
int[] lastTwo = numbers[^2..];     // [40, 50]
int[] middle = numbers[1..^1];     // [20, 30, 40]
int[] all = numbers[..];           // Copy of the whole array

List<int> list = [10, 20, 30];
// A new list (.NET 8+)
List<int> firstTwoItems = list[..2]; // [10, 20]

// Index and Range are real types you can store and pass around
Index lastIndex = ^1;
Range firstHalf = ..(numbers.Length / 2);
int[] half = numbers[firstHalf];

string word = "cheatsheet";
string tail = word[^5..];          // "sheet"
```

Since C# 13 you can also use `^` inside an object initializer:

```csharp
var countdown = new TimerRemaining
{
    Buffer =
    {
        [^1] = 0,                  // Last slot
        [^2] = 1
    }
};

public class TimerRemaining
{
    public int[] Buffer { get; set; } = new int[10];
}
```

## Lists

Lists are dynamic arrays that can grow or shrink in size. They provide flexibility and are generally the go-to collection type for most scenarios when you need a sequence of elements.

```csharp
using System.Collections.Generic;

// Create a list
List<string> names = new List<string>();      // Empty list
List<int> numbers = new List<int> { 1, 2, 3 }; // Initialized list

// Add elements  
names.Add("Alice");  // Add single element
// Add multiple elements
names.AddRange(new[] { "Bob", "Charlie" });

// Access elements
string first = names[0];  // Access by index
names[0] = "Alicia";      // Modify by index

// Remove elements
names.Remove("Bob");  // Remove specific element
names.RemoveAt(0);    // Remove element at index
// Remove all that match condition
names.RemoveAll(x => x.StartsWith("C"));
names.Clear();        // Remove all elements

// Search and query
bool contains = numbers.Contains(2);  // Check if contains value
int index = numbers.IndexOf(3);       // Find index of element
// Find all matching elements
List<int> filtered = numbers.FindAll(n => n > 1);
// Find first matching element
int found = numbers.Find(n => n > 2);

// Other operations
int count = numbers.Count;  // Number of elements
numbers.Sort();             // Sort list in-place
numbers.Reverse();          // Reverse list in-place
// Perform action on each element
numbers.ForEach(n => Console.WriteLine(n));
```

## Dictionary

Dictionaries store key-value pairs for fast lookups by key. They are essential when you need to quickly access values based on unique identifiers.

```csharp
using System.Collections.Generic;

// Create a dictionary
Dictionary<string, int> ages = new Dictionary<string, int>();
Dictionary<string, string> capitals =
    new Dictionary<string, string>
    {
        { "USA", "Washington D.C." },
        { "UK", "London" }
    };

// Index initializer, the other syntax (one initializer can't
// mix the two)
var moreCapitals = new Dictionary<string, string>
{
    ["France"] = "Paris",
    ["Japan"] = "Tokyo"
};

// Add entries
ages.Add("Alice", 30);
ages["Bob"] = 25;  // Add or update using indexer

// Access values

// Access by key (throws if not found)
int aliceAge = ages["Alice"];
// Safe access
bool success = ages.TryGetValue("Charlie", out int charlieAge);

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

// Or using deconstruction (C# 7+)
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
HashSet<string> fruits =
    new HashSet<string> { "Apple", "Banana", "Orange" };

// Add elements
uniqueNumbers.Add(1);  // Returns true if added
uniqueNumbers.Add(1);  // Returns false (already exists)
// Add multiple elements
uniqueNumbers.UnionWith(new[] { 2, 3, 4 });

// Check membership
bool contains = fruits.Contains("Apple"); // Fast lookup

// Remove elements
bool removed = fruits.Remove("Banana");

// Set operations
HashSet<int> setA = new HashSet<int> { 1, 2, 3 };
HashSet<int> setB = new HashSet<int> { 3, 4, 5 };

// Each method changes the set it is called on,
// so start from a copy

// Not "union": that word starts a union type in C# 15
var unionSet = new HashSet<int>(setA);
unionSet.UnionWith(setB);             // Union: { 1, 2, 3, 4, 5 }

var intersection = new HashSet<int>(setA);
intersection.IntersectWith(setB);     // Intersection: { 3 }

var difference = new HashSet<int>(setA);
difference.ExceptWith(setB);          // Difference: { 1, 2 }

var symmetric = new HashSet<int>(setA);
// Symmetric difference
symmetric.SymmetricExceptWith(setB);  // { 1, 2, 4, 5 }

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

// View next item without removing
string next = queue.Peek();
string dequeued = queue.Dequeue();  // Remove and return next item
int count = queue.Count;            // Number of items
bool contains = queue.Contains("Second");

// Stack (Last In, First Out)
Stack<int> stack = new Stack<int>();
stack.Push(1);                        // Add to top
stack.Push(2);
stack.Push(3);

int top = stack.Peek();        // View top item without removing
int popped = stack.Pop();      // Remove and return top item
int stackCount = stack.Count;  // Number of items
bool stackContains = stack.Contains(2);
```

**Additional resources:**

- [Collections overview (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/collections/)
- [Collection expressions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/collection-expressions)
- [Indices and ranges (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/operators/member-access-operators#indices-and-ranges)
- [Choosing a collection type (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/collections/selecting-a-collection-class)
- [System.Collections.Generic Namespace (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic)

