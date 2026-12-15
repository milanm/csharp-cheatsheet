# Errors and exceptions

Both languages use `throw`, `try`, `catch` and `finally`. In C#, you throw only exceptions, so a `catch` can pick the errors it handles by type, and the error is never `unknown`. Neither language lists the errors a function can throw in its signature.

## Throwing errors

<div class="pair">

```ts title="TypeScript"
function setAge(age: number): void {
  if (age < 0) {
    throw new RangeError("Age must be positive");
  }
}

throw new Error("Not found");
```

```csharp title="C#"
void SetAge(int age)
{
    if (age < 0)
    {
        throw new ArgumentOutOfRangeException(
            nameof(age), "Age must be positive");
    }
}

throw new InvalidOperationException("Not found");
```

</div>

TypeScript can throw any value, even a string. C# can throw only an object of a class that derives from `Exception`. Pick the most specific type that fits: `ArgumentException` for bad arguments, `InvalidOperationException` when the object is in the wrong state, `KeyNotFoundException` for a missing key.

## try, catch and finally

<div class="pair">

```ts title="TypeScript"
try {
  const user = JSON.parse(text);
  console.log(user.name);
} catch (e: unknown) {
  if (e instanceof SyntaxError) {
    console.log(`Bad JSON: ${e.message}`);
  } else {
    throw e;
  }
} finally {
  console.log("done");
}
```

```csharp title="C#"
try
{
    // using System.Text.Json;
    var user =
        JsonSerializer.Deserialize<User>(text);
    Console.WriteLine(user?.Name);
}
catch (JsonException e)
{
    Console.WriteLine($"Bad JSON: {e.Message}");
}
finally
{
    Console.WriteLine("done");
}
```

</div>

- A `catch` with a type catches only that type and the types derived from it. Other exceptions go up to the caller, so you don't need the `else { throw e; }` part.
- You can have more than one `catch`. The first one that matches runs, so put the most specific type first.
- To rethrow inside a `catch`, write `throw;`. It keeps the original stack trace, and `throw e;` replaces it.

## Exception filters

<div class="pair">

```ts title="TypeScript"
try {
  await download(url);
} catch (e) {
  if (e instanceof HttpError &&
      e.status === 404) {
    console.log("Not found");
  } else {
    throw e;
  }
}
```

```csharp title="C#"
// HttpStatusCode needs: using System.Net;
try
{
    await client.GetStringAsync(url);
}
catch (HttpRequestException e)
    when (e.StatusCode == HttpStatusCode.NotFound)
{
    Console.WriteLine("Not found");
}
```

</div>

A `when` filter decides if the `catch` runs at all. When the filter is `false`, the exception continues up as if the `catch` were not there, with its stack trace untouched.

## Custom errors

<div class="pair">

```ts title="TypeScript"
class NotFoundError extends Error {
  constructor(public readonly id: string) {
    super(`No item with id ${id}`);
    this.name = "NotFoundError";
  }
}

throw new NotFoundError("42");
```

```csharp title="C#"
throw new NotFoundException("42");

public class NotFoundException(string id)
    : Exception($"No item with id {id}")
{
    public string Id { get; } = id;
}
```

</div>

End the name of an exception class with `Exception`. The type name is part of every stack trace, so you don't set a `name` property.

## Errors in async code

<div class="pair">

```ts title="TypeScript"
try {
  const user = await fetchUser("42");
} catch (e) {
  console.log("Could not load the user");
}

fetchUser("42").catch(e => console.log(e));
```

```csharp title="C#"
try
{
    var user = await FetchUserAsync("42");
}
catch (HttpRequestException)
{
    Console.WriteLine("Could not load the user");
}
```

</div>

`await` rethrows the exception of a failed `Task`, so `try` and `catch` work the same as in synchronous code. C# has no `.catch()` on a `Task`; use `await` inside `try`. [Async and await](07-async-and-await.md) shows what happens when several tasks fail.

## Cleanup with using

<div class="pair">

<!-- ts-context
/// <reference lib="esnext.disposable" />
declare function openLog(path: string):
  Disposable & { write(text: string): void };
-->
```ts title="TypeScript"
// TypeScript 5.2+, with "esnext.disposable"
// in lib in tsconfig.json
{
  using file = openLog("log.txt");
  file.write("started");
} // file[Symbol.dispose]() runs here
```

```csharp title="C#"
{
    using var file = File.CreateText("log.txt");
    file.Write("started");
} // file.Dispose() runs here
```

</div>

Both run the cleanup at the end of the block, also when an exception is thrown, so you don't need a `finally` for it. [Disposing resources](../19-disposing-resources.md) shows how to write a type that works with `using`.

[Exceptions](../18-exceptions.md) has more on exception types, filters and performance.
