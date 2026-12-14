# Async and await

C# had `async` and `await` first, and the model is the same: an `async` function returns something you can `await`. A `Promise<T>` becomes a `Task<T>`. The big difference is threads. JavaScript runs your code on one thread, while .NET can continue after an `await` on any thread from the thread pool.

## Async functions

<div class="pair">

```ts title="TypeScript"
async function getUser(id: string): Promise<User> {
  const response = await fetch(`/api/users/${id}`);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  return (await response.json()) as User;
}
```

```csharp title="C#"
async Task<User> GetUserAsync(HttpClient http, string id)
{
    // Throws HttpRequestException when the status is not 2xx
    var user = await http.GetFromJsonAsync<User>($"/api/users/{id}");
    return user ?? throw new InvalidOperationException($"User {id} not found");
}
```

</div>

- `Promise<void>` becomes `Task`, and `Promise<T>` becomes `Task<T>`.
- By convention, the names of async methods end with `Async`.
- Don't write `async void`. An exception in it can crash the process, because nobody awaits it. The only exception is event handlers.
- Create one `HttpClient` and reuse it. In ASP.NET Core, get it from `IHttpClientFactory`.

## Running tasks in parallel

<div class="pair">

```ts title="TypeScript"
const [user, orders] = await Promise.all([
  getUser(id),
  getOrders(id),
]);

const first = await Promise.race([fromCache(), fromApi()]);
```

```csharp title="C#"
var userTask = GetUserAsync(http, id);
var ordersTask = GetOrdersAsync(http, id);
await Task.WhenAll(userTask, ordersTask);
var user = await userTask;        // Already done, no extra wait
var orders = await ordersTask;

var winner = await Task.WhenAny(FromCacheAsync(), FromApiAsync());
var first = await winner;
```

</div>

A task starts when you call the method, the same as a promise. `Task.WhenAny` returns the task that finished first, so you `await` it once more to get its value.

| TypeScript | C# |
|---|---|
| `Promise.all` | `Task.WhenAll` |
| `Promise.race` | `Task.WhenAny` |
| `Promise.allSettled` | `Task.WhenAll`, then check each task's `IsCompletedSuccessfully` |
| `Promise.resolve(value)` | `Task.FromResult(value)` |
| `await new Promise(r => setTimeout(r, 1000))` | `await Task.Delay(1000)` |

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
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
var response = await http.GetAsync(url, cts.Token);

using var manual = new CancellationTokenSource();
cancelButton.Click += (_, _) => manual.Cancel();
await DownloadAsync(url, manual.Token);
```

</div>

`CancellationTokenSource` is the `AbortController`, and `CancellationToken` is the `AbortSignal`. Most async .NET APIs take a token as the last parameter, so pass it down through every call. A cancelled operation throws `OperationCanceledException`.

## Async streams

<div class="pair">

```ts title="TypeScript"
async function* readPages(): AsyncGenerator<Page> {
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
var report = await Task.Run(() => BuildReport(data));
```

Because code after an `await` may run on another thread, two tasks can change the same object at the same time. Use `lock`, `System.Threading.Lock` (.NET 9+), or the types in `System.Collections.Concurrent` for shared state. See [Asynchronous programming](../13-asynchronous-programming.md).
