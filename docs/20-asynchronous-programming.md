<div id="asynchronous-programming"></div>

# Asynchronous programming

Asynchronous code does not block a thread while it waits for a file, a database or the network. With `async` and `await`, it reads almost like normal code. Use it for I/O. For work that keeps the CPU busy, use `Task.Run` or parallel code instead.

## When to use asynchronous programming

Understanding when to use async code is crucial. Use async code for **I/O-bound operations**:
- Network requests
- Database operations
- File system operations
- Web API calls
- User input

Don't use it for **CPU-bound operations**. For computationally intensive work, use:
- `Task.Run` to offload work to a background thread
- Parallel processing APIs for data parallelism

## Async and await basics

```csharp
// Create one HttpClient and reuse it. A new client per request
// can run out of sockets.
// In ASP.NET Core, get clients from IHttpClientFactory instead.
private static readonly HttpClient client = new HttpClient();

// Async method declaration
public async Task<string> DownloadDataAsync(string url)
{
    // Asynchronously wait for the HTTP request
    string result = await client.GetStringAsync(url);
    
    return result;
}

// Calling async methods
public async Task ProcessDataAsync()
{
    Console.WriteLine("Starting data download...");
    
    // Await the asynchronous operation
    string data = await DownloadDataAsync(
        "https://example.com/api/data");
    
    Console.WriteLine($"Downloaded {data.Length} characters");
}

// Void async methods (event handlers)
public async void Button_Click(object sender, EventArgs e)
{
    try
    {
        await ProcessDataAsync();
        MessageBox.Show("Download complete!");
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Error: {ex.Message}");
    }
}
```

## Guidelines for async methods

1. **Naming convention**: Append "Async" to method names that return Task or Task<T>
2. **Return types**:
    - Use Task<T> for methods that return a value
    - Use Task for methods that don't return a value
    - Avoid async void except for event handlers
3. **Async all the way**: Convert entire call chains to async to avoid blocking
4. **ConfigureAwait**: Use ConfigureAwait(false) in library code to avoid forcing context

## Task-based asynchronous pattern

The Task-based asynchronous pattern (TAP) is the recommended approach for asynchronous programming in C#. It uses `Task` and `Task<T>` to represent ongoing work and provides rich composition capabilities.

```csharp
// Create and return a Task
public Task<int> CalculateAsync(int a, int b)
{
    return Task.Run(() =>
    {
        // CPU-bound work runs on a thread-pool thread
        long sum = 0;
        for (int i = 0; i < 100_000_000; i++)
            sum += i % (a + b + 1);
        return (int)(sum % 1000);
    });
}

// Task.WhenAll - run multiple tasks in parallel
public async Task ProcessMultipleAsync()
{
    Task<string> task1 = DownloadDataAsync(
        "https://example.com/api/1");
    Task<string> task2 = DownloadDataAsync(
        "https://example.com/api/2");
    Task<string> task3 = DownloadDataAsync(
        "https://example.com/api/3");
    
    // Wait for all tasks to complete
    string[] results = await Task.WhenAll(task1, task2, task3);
    
    // Process results
    foreach (string result in results)
    {
        Console.WriteLine($"Result length: {result.Length}");
    }
}

// Task.WhenAny - wait for the first task to complete
public async Task<string> GetFastestResponseAsync()
{
    Task<string> task1 = DownloadDataAsync(
        "https://example.com/api/1");
    Task<string> task2 = DownloadDataAsync(
        "https://example.com/api/2");
    
    // Wait for the first task to complete
    Task<string> completedTask = await Task.WhenAny(task1, task2);
    
    // Get the result from the completed task
    return await completedTask;
}

// Task.WhenEach (.NET 9+) - process tasks in the order they
// finish
public async Task ProcessAsTheyCompleteAsync(
    IEnumerable<string> urls)
{
    List<Task<string>> downloads =
        urls.Select(DownloadDataAsync).ToList();

    await foreach (Task<string> finished in
        Task.WhenEach(downloads))
    {
        // Already completed, so this just unwraps or throws
        string result = await finished;
        Console.WriteLine($"Got {result.Length} characters");
    }
}

// Task.WaitAsync (.NET 6+) - add a timeout or cancellation to
// any task
string data = await DownloadDataAsync(url)
    .WaitAsync(TimeSpan.FromSeconds(5));
```

When to use different task composition methods:
1. **Task.WhenAll**: Use when you need the results of all operations and they can run concurrently
2. **Task.WhenAny**: Use for implementing timeouts, racing operations, or taking the first available result
3. **Task.WhenEach**: Use when you want to handle each result as soon as it is ready, instead of looping over `WhenAny`
4. **Task.Run**: Use for CPU-bound work that needs to be offloaded from the current thread
5. **Task.Delay**: Use for implementing timeouts or periodic operations in async methods

## Exception handling in async code

```csharp
public async Task ExceptionHandlingExampleAsync()
{
    try
    {
        // Multiple awaits in one try block
        string data = await DownloadDataAsync(
            "https://example.com/api/data");
        int result = await ParseDataAsync(data);
        await SaveResultAsync(result);
    }
    catch (HttpRequestException ex)
    {
        // Handle network-related exceptions
        Console.WriteLine($"Network error: {ex.Message}");
    }
    catch (JsonException ex)   // using System.Text.Json;
    {
        // Handle JSON parsing exceptions
        Console.WriteLine($"Invalid data format: {ex.Message}");
    }
    catch (Exception ex)
    {
        // Handle all other exceptions
        Console.WriteLine($"Unexpected error: {ex.Message}");
    }
}

// Aggregate exceptions with Task.WhenAll
public async Task HandleMultipleExceptionsAsync()
{
    var tasks = new List<Task>();
    
    for (int i = 0; i < 5; i++)
    {
        int taskNumber = i;
        tasks.Add(Task.Run(async () =>
        {
            if (taskNumber % 2 == 0)
            {
                await Task.Delay(100);
                throw new Exception($"Task {taskNumber} failed");
            }
        }));
    }
    
    try
    {
        await Task.WhenAll(tasks);
    }
    catch (Exception)
    {
        // Check for all exceptions
        foreach (var task in tasks)
        {
            if (task.Exception != null)
            {
                Console.WriteLine(
                    task.Exception.InnerException.Message);
            }
        }
    }
}
```

## Async exception handling best practices

1. Always handle exceptions in async methods, especially in async void methods
2. Be aware that `Task.WhenAll` throws only the first exception; check all tasks for exceptions
3. Use `AggregateException.Flatten()` to simplify handling multiple exceptions
4. Consider using a global exception handler for unhandled exceptions in async code
5. Remember that exceptions in async methods are captured and placed on the returned Task

## Cancellation in async operations

Cancellation allows long-running operations to be stopped gracefully. The `CancellationToken` mechanism provides a standardized way to implement cancellation in async methods.

```csharp
public async Task DemonstrateCancellationAsync()
{
    // Create cancellation token source
    using CancellationTokenSource cts =
        new CancellationTokenSource();
    
    // Set timeout after 5 seconds
    cts.CancelAfter(TimeSpan.FromSeconds(5));
    
    try
    {
        await LongRunningOperationAsync(cts.Token);
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Operation was canceled");
    }
}

public async Task LongRunningOperationAsync(
    CancellationToken cancellationToken)
{
    for (int i = 0; i < 100; i++)
    {
        // Check cancellation before doing work
        cancellationToken.ThrowIfCancellationRequested();
        
        // Perform some work
        Console.WriteLine($"Working on step {i}");
        
        // Wait with cancellation support
        await Task.Delay(100, cancellationToken);
    }
}

// Example of cancelling a web request
public async Task<string> DownloadWithTimeoutAsync(
    string url, TimeSpan timeout)
{
    using CancellationTokenSource cts =
        new CancellationTokenSource(timeout);
    
    try
    {
        return await client.GetStringAsync(url, cts.Token);
    }
    catch (OperationCanceledException)
    {
        throw new TimeoutException(
            $"The request to {url} timed out after " +
            $"{timeout.TotalSeconds} seconds");
    }
}
```

## ValueTask and async streams (C# 8.0+)

`ValueTask` and async streams are newer features that enhance async programming in specific scenarios by improving performance and extending the asynchronous model to sequences.

```csharp
// ValueTask for potentially synchronous, high-performance
// scenarios
public ValueTask<int> GetValueAsync(
    bool alreadyCached, int cachedValue)
{
    if (alreadyCached)
    {
        // Return immediately without allocating a Task
        return new ValueTask<int>(cachedValue);
    }
    
    // Fall back to async path
    return new ValueTask<int>(GetValueSlowlyAsync());
}

private async Task<int> GetValueSlowlyAsync()
{
    await Task.Delay(100);
    return 42;
}

// Async streams with IAsyncEnumerable
// Needs using System.Runtime.CompilerServices;
public async IAsyncEnumerable<string> GetDataStreamAsync(
    [EnumeratorCancellation]
    CancellationToken cancellationToken = default)
{
    for (int i = 0; i < 10; i++)
    {
        // Check cancellation
        cancellationToken.ThrowIfCancellationRequested();
        
        // Simulate work
        await Task.Delay(100, cancellationToken);
        
        // Yield a result
        yield return $"Item {i}";
    }
}

// Consuming async streams
public async Task ConsumeAsyncStreamAsync()
{
    await foreach (string item in GetDataStreamAsync())
    {
        Console.WriteLine(item);
    }
    
    // With cancellation
    using CancellationTokenSource cts =
        new CancellationTokenSource(TimeSpan.FromSeconds(1));
    
    try
    {
        await foreach (string item in
            GetDataStreamAsync().WithCancellation(cts.Token))
        {
            Console.WriteLine(item);
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Stream processing was canceled");
    }
}
```

