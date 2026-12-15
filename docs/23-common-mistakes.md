<div id="common-mistakes"></div>

# Common C# mistakes

Each mistake on this page compiles, and most of them run without an error. You see the problem only in the result. Each section shows the wrong code with an input that makes the problem visible, then the fix with the same check. Every `// prints` comment is the real output on .NET 11. The `const` section is the one exception, because it needs two projects.

| Mistake | Do this instead |
|---|---|
| [`throw ex;` in a `catch` block](#throw-ex-instead-of-throw) | Write `throw;`, which keeps the stack trace |
| [`catch (Exception)` that returns a default value](#catching-exception-and-hiding-the-error) | Catch only the exceptions you can handle |
| [`First` where only one match is valid](#first-when-only-one-match-is-valid) | Use `Single`, which throws on a second match |
| [`FirstOrDefault` on a list of numbers](#firstordefault-on-a-list-of-numbers) | Use `int?`, so that "not found" is `null` |
| [`Count() > 0` to check for items](#count--0-instead-of-any) | Use `Any()`, which stops at the first item |
| [`IEnumerable<T>` in a database query](#ienumerable-instead-of-iqueryable) | Keep `IQueryable<T>` until the query is complete |
| [`Task.WhenAll` over a long list](#taskwhenall-with-no-limit) | Use `Parallel.ForEachAsync` with a limit (.NET 6+) |
| [A `CancellationToken` that is not passed on](#a-cancellationtoken-that-is-not-passed-on) | Pass the token to every call that takes one |
| [`public const` for a value that can change](#public-const-for-a-value-that-can-change) | Use `static readonly` |
| [A `class` for a small value](#a-class-for-a-small-value) | Use a `readonly record struct` (C# 10+) |
| [A `StreamWriter` that is never disposed](#a-streamwriter-that-is-never-disposed) | Create it with `using` |
| [`DateTime.Now` inside your logic](#datetimenow-inside-your-logic) | Pass in a `TimeProvider` (.NET 8+) |

## `throw ex` instead of `throw`

When you rethrow with `throw ex;`, .NET starts the stack trace again in the current method. The stack trace no longer shows the method where the error happened, so the log shows the wrong method. Code analysis rule CA2200 warns about it.

```csharp
try
{
    Save();
}
catch (Exception ex)
{
    // Does the stack trace still name the method that failed?
    // prints False
    Console.WriteLine(ex.StackTrace!.Contains("WriteFile"));
}

void Save()
{
    try
    {
        WriteFile();
    }
    catch (Exception ex)
    {
        // prints Save failed: Disk is full
        Console.WriteLine($"Save failed: {ex.Message}");
        throw ex;
    }
}

void WriteFile() => throw new IOException("Disk is full");
```

Use `throw;` with no variable. It rethrows the same exception with its original stack trace.

```csharp
void Save()
{
    try
    {
        WriteFile();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Save failed: {ex.Message}");
        throw;
    }
}
// With the same check, the program now prints True
```

For `try`, `catch` and `finally`, see [Exceptions](#exceptions).

## Catching `Exception` and hiding the error

A `catch (Exception)` block that returns a default value turns every error into a normal result. A missing price and a bug in your code look the same, and the caller gets a wrong answer with no error.

```csharp
var prices = new Dictionary<string, decimal> { ["apple"] = 1.2m };

// There is no price for "pear", but the caller gets no error
Console.WriteLine(Total(["apple", "pear"]));  // prints 0

decimal Total(string[] items)
{
    try
    {
        return items.Sum(item => prices[item]);
    }
    catch (Exception)
    {
        return 0;
    }
}
```

Catch only the exceptions you can handle, and let the others go up to a caller that can log them. If you catch `Exception` only to log it, end the `catch` block with `throw;`. Code analysis rule CA1031, which is off by default, finds `catch (Exception)` blocks.

```csharp
var prices = new Dictionary<string, decimal> { ["apple"] = 1.2m };

try
{
    Console.WriteLine(Total(["apple", "pear"]));
}
catch (KeyNotFoundException ex)
{
    // The caller now sees the real error
    // prints KeyNotFoundException
    Console.WriteLine(ex.GetType().Name);
}

decimal Total(string[] items) => items.Sum(item => prices[item]);
```

## `First` when only one match is valid

`First` returns the first match and ignores the others. If a second match means your data is wrong, `First` hides that. `Single` throws an exception when it finds a second match.

```csharp
string email = "ana@example.com";
List<Account> accounts = [new(1, email), new(2, email)];

// Two accounts have the same email, and nothing stops the code
var account = accounts.First(a => a.Email == email);
Console.WriteLine(account.Id);  // prints 1

record Account(int Id, string Email);
```

Use `Single` when one match is the only valid result. Use `SingleOrDefault` when "no match" is also valid. It still throws on a second match.

```csharp
string email = "ana@example.com";
List<Account> accounts = [new(1, email), new(2, email)];

try
{
    var account = accounts.Single(a => a.Email == email);
    Console.WriteLine(account.Id);
}
catch (InvalidOperationException ex)
{
    // prints Sequence contains more than one matching element
    Console.WriteLine(ex.Message);
}

record Account(int Id, string Email);
```

`First` is the right choice when several matches are normal and you want the first one, such as the newest order after `OrderByDescending`. For the other element methods, see [Element operations](#element-operations) on the LINQ page.

## `FirstOrDefault` on a list of numbers

When nothing matches, `FirstOrDefault` returns the default value of the type. For `int`, that is 0. If 0 is also a real value in your data, you can't tell "found 0" from "found nothing".

```csharp
int[] scores = [0, 7, 9];

int low = scores.FirstOrDefault(s => s < 5);
int high = scores.FirstOrDefault(s => s > 100);

// "Found 0" and "found nothing" give the same result
Console.WriteLine($"{low} {high}");  // prints 0 0
```

Read the values as `int?`. Then "found nothing" is `null`, and you can't confuse it with 0.

```csharp
int[] scores = [0, 7, 9];

int? low = scores.Cast<int?>().FirstOrDefault(s => s < 5);
int? high = scores.Cast<int?>().FirstOrDefault(s => s > 100);

Console.WriteLine(low);           // prints 0
Console.WriteLine(high is null);  // prints True
```

If a value can never be in your data, such as -1 for a score, you can also pass it as the default, as in `scores.FirstOrDefault(s => s > 100, -1)` (.NET 6+).

## `Count() > 0` instead of `Any()`

On a lazy sequence, such as an iterator or a query, `Count()` reads every item to count them, even when you only need to know if there is one. `Any()` stops at the first item. Code analysis rule CA1827 finds this.

```csharp
int read = 0;

IEnumerable<int> LoadOrders()
{
    for (int id = 1; id <= 1_000_000; id++)
    {
        read++;
        yield return id;
    }
}

Console.WriteLine(LoadOrders().Count() > 0);  // prints True
Console.WriteLine(read);                      // prints 1000000
```

The next block uses the same `LoadOrders` method and resets the counter.

```csharp
read = 0;
Console.WriteLine(LoadOrders().Any());  // prints True
Console.WriteLine(read);                // prints 1
```

For a `List<T>` or an array, read the `Count` or `Length` property instead of calling `Any()`. Code analysis rule CA1860 suggests it, because the property is faster and says what you mean.

## `IEnumerable` instead of `IQueryable`

With `IQueryable<T>`, a LINQ provider such as Entity Framework Core turns the query into SQL, and the database does the filtering. If the query passes through an `IEnumerable<T>` parameter or variable, the next `Where` is the in-memory version. The provider never sees that filter. It loads all the rows the query returns without it, and your app filters them in memory.

The example uses `AsQueryable()` on an array, so both versions run in memory and return the same numbers. The check shows what the provider receives, which is the part that changes with a real database.

```csharp
IQueryable<int> rows = new[] { 5, 12, 40 }.AsQueryable();

// The parameter type makes Where run in memory
IEnumerable<int> Large(IEnumerable<int> source) =>
    source.Where(n => n > 10);

var query = Large(rows);
// The result is no longer a query that a provider can translate
Console.WriteLine(query is IQueryable<int>);  // prints False
```

Keep `IQueryable<T>` in parameters and return types until the query is complete. Then call `ToList()` or `ToListAsync()` once.

```csharp
IQueryable<int> rows = new[] { 5, 12, 40 }.AsQueryable();

IQueryable<int> Large(IQueryable<int> source) =>
    source.Where(n => n > 10);

var query = Large(rows);
Console.WriteLine(query is IQueryable<int>);  // prints True
// The filter is part of what the provider receives
// prints System.Int32[].Where(n => (n > 10))
Console.WriteLine(query.Expression);
```

## `Task.WhenAll` with no limit

`Task.WhenAll` doesn't limit anything. It reads `ids.Select(...)`, which calls `CallAsync` for every item, and every call starts immediately. With a long list, that is hundreds of calls to one server at the same time. `Parallel.ForEachAsync` (.NET 6+) runs only as many calls at once as you allow.

```csharp
var ids = Enumerable.Range(1, 50);

// Starts all 50 calls at the same time
await Task.WhenAll(ids.Select(id => Api.CallAsync(id)));
Console.WriteLine(Api.MostAtOnce);  // prints 50

// Counts how many calls run at the same time
static class Api
{
    static readonly object gate = new();
    static int running;
    public static int MostAtOnce;

    public static async Task CallAsync(
        int id, CancellationToken token = default)
    {
        lock (gate) MostAtOnce = Math.Max(MostAtOnce, ++running);
        await Task.Delay(100, token);
        lock (gate) running--;
    }
}
```

Set `MaxDegreeOfParallelism` to the number of calls the server can take. Without it, `Parallel.ForEachAsync` runs at most `Environment.ProcessorCount` calls at once. Run this block as its own program, with the same `Api` class.

```csharp
var ids = Enumerable.Range(1, 50);
var options = new ParallelOptions { MaxDegreeOfParallelism = 4 };

// Runs at most 4 calls at the same time
await Parallel.ForEachAsync(ids, options,
    async (id, token) => await Api.CallAsync(id, token));
Console.WriteLine(Api.MostAtOnce);  // prints 4
```

`Task.WhenAll` is still the right tool for a few calls that you know in advance, as in [Asynchronous programming](#task-based-asynchronous-pattern).

## A `CancellationToken` that is not passed on

A method that takes a `CancellationToken` needs to pass it to the calls it makes. If it doesn't, canceling has no effect, and the work runs to the end. Code analysis rule CA2016 finds these calls.

```csharp
using var cts = new CancellationTokenSource();
// The user cancels after 250 ms
cts.CancelAfter(250);
int copied = 0;

try
{
    await CopyFilesAsync(cts.Token);
}
catch (OperationCanceledException) { }
Console.WriteLine(copied);  // prints 10

async Task CopyFilesAsync(CancellationToken token)
{
    for (int i = 0; i < 10; i++)
    {
        // Each file takes 100 ms, and the token is not used
        await Task.Delay(100);
        copied++;
    }
}
```

Pass the token on. `Task.Delay` then throws `OperationCanceledException` as soon as the user cancels, and the loop ends.

```csharp
async Task CopyFilesAsync(CancellationToken token)
{
    for (int i = 0; i < 10; i++)
    {
        await Task.Delay(100, token);
        copied++;
    }
}
// With the same check, the program now prints 2.
// The number can change on a slow machine.
```

For timeouts and linked tokens, see [Cancellation in async operations](#cancellation-in-async-operations).

## `public const` for a value that can change

The compiler copies the value of a `const` into every assembly that uses it. If a library changes the value, apps built against the old version keep the old value until you rebuild them.

This example needs two projects, an app and a library, so you can't run it as one file. The comments show what the app prints after you replace only the library.

```csharp
// The app, built against version 1 of the library
Console.WriteLine(Limits.MaxItems);
// With version 2 of the library and no rebuild, prints 10

// The library, version 2 (version 1 had 10)
public static class Limits
{
    public const int MaxItems = 20;
}
```

A `static readonly` field is read when the program runs, so the app gets the new value without a rebuild. Keep `const` for values that never change, such as the number of days in a week.

```csharp
// The app, built against version 1 of the library
Console.WriteLine(Limits.MaxItems);
// With version 2 of the library and no rebuild, prints 20

// The library, version 2 (version 1 had 10)
public static class Limits
{
    public static readonly int MaxItems = 20;
}
```

For `init` and `required`, see [Constants, readonly, init and required](#constants-readonly-init-and-required).

## A `class` for a small value

Assigning a class copies the reference, so both variables point to the same object. A change through one variable is visible through the other, and `==` compares references, not values.

```csharp
var start = new Point { X = 1, Y = 2 };
var moved = start;
moved.X = 10;

Console.WriteLine(start.X);  // prints 10
Console.WriteLine(moved == new Point { X = 10, Y = 2 });
// prints False

public class Point
{
    public int X { get; set; }
    public int Y { get; set; }
}
```

For a small value, such as a point or an amount of money, use a `readonly record struct` (C# 10+). Assigning it copies the value, `with` makes a changed copy, and `==` compares the values.

```csharp
var start = new Point(1, 2);
var moved = start with { X = 10 };

Console.WriteLine(start.X);                    // prints 1
Console.WriteLine(moved == new Point(10, 2));  // prints True

public readonly record struct Point(int X, int Y);
```

To choose between `class`, `struct`, `record` and `record struct`, see [Equality](#class-struct-record-or-record-struct).

## A `StreamWriter` that is never disposed

`StreamWriter` keeps text in a buffer and writes it to the file later. If you never dispose it, the text can stay in the buffer and never reach the file.

```csharp
var writer = new StreamWriter("orders.log");
writer.Write("Order 42 shipped");

// The text is still in the buffer
var file = new FileInfo("orders.log");
Console.WriteLine(file.Length);  // prints 0
```

Create the writer with `using`. When the block ends, `Dispose` writes the buffer and closes the file.

```csharp
using (var writer = new StreamWriter("orders.log"))
{
    writer.Write("Order 42 shipped");
}

var file = new FileInfo("orders.log");
Console.WriteLine(file.Length);  // prints 16
```

`HttpClient` is the exception. Don't create and dispose one for each request. Reuse one instance, or use `IHttpClientFactory`, as [Disposing resources](#rules-to-remember) explains.

## `DateTime.Now` inside your logic

`DateTime.Now` reads the clock and the time zone of the machine that runs the code. A method that calls it can give a different answer on another day or on another server, and a test can't choose the time.

```csharp
var trialEnd = new DateTime(2026, 6, 1);

// The result depends on the day you run the code
Console.WriteLine(Trial.IsOver(trialEnd));
// prints True on any day after 1 June 2026

static class Trial
{
    public static bool IsOver(DateTime end) => DateTime.Now > end;
}
```

Pass in a `TimeProvider` (.NET 8+). The app passes `TimeProvider.System`, and a test passes a clock with a fixed time. The `Microsoft.Extensions.TimeProvider.Testing` package has `FakeTimeProvider`, a test clock that you can use as it is.

```csharp
var trialEnd = new DateTimeOffset(
    2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

// A test picks the time, one day before the trial ends
var clock = new FixedClock(trialEnd.AddDays(-1));
Console.WriteLine(Trial.IsOver(trialEnd, clock));  // prints False

static class Trial
{
    public static bool IsOver(
        DateTimeOffset end, TimeProvider clock) =>
        clock.GetUtcNow() > end;
}

// A clock that always returns the same time
sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
```

**Additional resources:**

- [Best practices for exceptions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Code quality rules, such as CA1827 and CA2016 (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/quality-rules/)
- [Client and server evaluation in EF Core (Microsoft Docs)](https://learn.microsoft.com/en-us/ef/core/querying/client-eval)
- [Cancellation in managed threads (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/threading/cancellation-in-managed-threads)
- [Guidelines for using HttpClient (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines)
- [What is TimeProvider? (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/datetime/timeprovider-overview)
