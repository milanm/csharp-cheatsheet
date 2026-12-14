# Async and await

C# had `async` and `await` first, and the model is the same. An `async` function returns something you can `await`. A `Promise<T>` becomes a `Task<T>`. The big difference is threads. JavaScript runs your code on one thread, while .NET can continue after an `await` on any thread from the thread pool.

## Async functions

<div class="pair">

```ts title="TypeScript"
async function getUser(
  id: string
): Promise<User> {
  const response =
    await fetch(`/api/users/${id}`);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  return (await response.json()) as User;
}
```

```csharp title="C#"
async Task<User> GetUserAsync(
    HttpClient http, string id)
{
    // A relative URL needs http.BaseAddress.
    // A status other than 2xx throws
    // HttpRequestException.
    var user = await http.GetFromJsonAsync<User>(
        $"/api/users/{id}");
    return user
        ?? throw new InvalidOperationException(
            $"User {id} not found");
}
```

</div>

- `Promise<void>` becomes `Task`, and `Promise<T>` becomes `Task<T>`.
- By convention, the names of async methods end with `Async`.
- Don't write `async void`. An exception in it can crash the process, because nobody awaits it. The only exception is event handlers.
- Create one `HttpClient` and reuse it. In ASP.NET Core, get it from `IHttpClientFactory`.
- `as User` in TypeScript only tells the compiler what to expect. `GetFromJsonAsync<User>` builds a real `User` object. A field missing from the JSON gets its default value, unless you mark the property `required`.

## Running tasks in parallel

<div class="pair">

```ts title="TypeScript"
const [user, orders] = await Promise.all([
  getUser(id),
  getOrders(id),
]);

const first = await Promise.race([
  fromCache(),
  fromApi(),
]);
```

```csharp title="C#"
var userTask = GetUserAsync(http, id);
var ordersTask = GetOrdersAsync(http, id);
await Task.WhenAll(userTask, ordersTask);
// Already done, no extra wait
var user = await userTask;
var orders = await ordersTask;

var winner = await Task.WhenAny(
    FromCacheAsync(), FromApiAsync());
var first = await winner;
```

</div>

A task starts when you call the method, the same as a promise. `Task.WhenAny` returns the task that finished first, so you `await` it once more to get its value.

Failures work differently. `Promise.all` rejects as soon as one promise fails. `await Task.WhenAll` waits until every task has finished, then throws the first exception. Neither one cancels the work that is still running.

| TypeScript | C# |
|---|---|
| `Promise.all` | `Task.WhenAll` |
| `Promise.race` | `Task.WhenAny` |
| `Promise.allSettled` | Catch each task's exception yourself, then `Task.WhenAll` (see below) |
| `Promise.resolve(value)` | `Task.FromResult(value)` |
| `await new Promise(r => setTimeout(r, 1000))` | `await Task.Delay(1000)` |

`Task.WhenAll` has no `allSettled` mode. Wrap each task so it returns a result instead of throwing:

<div class="pair">

```ts title="TypeScript"
const results = await Promise.allSettled([
  Promise.resolve(42),
  Promise.reject(new Error("Boom")),
]);
// [{ status: "fulfilled", value: 42 },
//  { status: "rejected", reason: Error("Boom") }]
```

```csharp title="C#"
Task<int>[] tasks = [
    Task.FromResult(42),
    Task.FromException<int>(
        new Exception("Boom")),
];
string[] results =
    await Task.WhenAll(tasks.Select(SettleAsync));
// ["ok: 42", "error: Boom"]

static async Task<string> SettleAsync(
    Task<int> task)
{
    try
    {
        return $"ok: {await task}";
    }
    catch (OperationCanceledException)
    {
        return "canceled";
    }
    catch (Exception ex)
    {
        return $"error: {ex.Message}";
    }
}
```

</div>

## Cancellation and timeouts

<div class="pair">

```ts title="TypeScript"
const response = await fetch(url, {
  signal: AbortSignal.timeout(5000),
});

const controller = new AbortController();
cancelButton.onclick = () => controller.abort();
await download(url, controller.signal);
```

```csharp title="C#"
using var cts = new CancellationTokenSource(
    TimeSpan.FromSeconds(5));
var response =
    await http.GetAsync(url, cts.Token);

using var manual = new CancellationTokenSource();
EventHandler onCancel = (_, _) => manual.Cancel();
cancelButton.Click += onCancel;
try
{
    await DownloadAsync(url, manual.Token);
}
finally
{
    // A later click must not reach
    // a disposed source
    cancelButton.Click -= onCancel;
}
```

</div>

`CancellationTokenSource` is the `AbortController`, and `CancellationToken` is the `AbortSignal`. Most async .NET APIs take a token as the last parameter, so pass it down through every call. A cancelled operation throws `OperationCanceledException`.

## Async streams

<div class="pair">

```ts title="TypeScript"
async function* readPages():
    AsyncGenerator<Page> {
  for (let page = 1; ; page++) {
    const result = await fetchPage(page);
    if (result.items.length === 0) return;
    yield result;
  }
}

for await (const page of readPages()) {
  console.log(page.items.length);
}
```

```csharp title="C#"
async IAsyncEnumerable<Page> ReadPagesAsync()
{
    for (var page = 1; ; page++)
    {
        var result = await FetchPageAsync(page);
        if (result.Items.Count == 0) yield break;
        yield return result;
    }
}

await foreach (var page in ReadPagesAsync())
{
    Console.WriteLine(page.Items.Count);
}
```

</div>

## CPU work and threads

In the browser or Node.js, CPU-heavy code blocks everything until it finishes. In .NET, you can move it to another thread with `Task.Run`:

```csharp
var report =
    await Task.Run(() => BuildReport(data));
```

In console and server apps, code after an `await` usually continues on a thread pool thread. In a desktop app, it goes back to the UI thread. Because code after an `await` can run on another thread, two tasks can change the same object at the same time. Use `lock`, `System.Threading.Lock` (.NET 9+), or the types in `System.Collections.Concurrent` for shared state. See [Asynchronous programming](../20-asynchronous-programming.md).
