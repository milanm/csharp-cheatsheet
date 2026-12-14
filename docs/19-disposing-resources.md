<div id="disposing-resources"></div>

# Disposing resources

Some objects hold resources that the garbage collector does not free in time, such as open files, network sockets and database connections. These types implement `IDisposable`. Call `Dispose` when you are done with them, and let a `using` statement do it for you, so it also happens when an exception is thrown.

## using statements and declarations

A `using` statement calls `Dispose` at the end of its block. A `using` declaration (C# 8+) calls it at the end of the enclosing scope, and it saves a level of indentation.

```csharp
using (var reader = new StreamReader("data.txt"))
{
    Console.WriteLine(reader.ReadLine());
}   // reader.Dispose() runs here, also after an exception

void WriteReport()
{
    using var writer = new StreamWriter("report.txt");   // C# 8+
    writer.WriteLine("Total: 42");
}   // writer.Dispose() runs here
```

## await using and IAsyncDisposable

Types that need asynchronous work to clean up, such as flushing a stream to the network, implement `IAsyncDisposable`. Use `await using` with them.

```csharp
// FileStream implements IAsyncDisposable
await using var stream = File.Create("log.txt");
await stream.WriteAsync("Started\n"u8.ToArray());

await using (var connection = await OpenConnectionAsync())
{
    // Use the connection
}   // await connection.DisposeAsync() runs here
```

## Writing a disposable type

When your class owns a disposable object, the class must be disposable too. For a `sealed` class that owns only managed objects, this is enough. Make `Dispose` safe to call twice, and throw `ObjectDisposedException` when someone uses the object after that.

```csharp
public sealed class ReportWriter : IDisposable
{
    private readonly StreamWriter _writer;
    private bool _disposed;

    public ReportWriter(string path) =>
        _writer = new StreamWriter(path);

    public void Write(string line)
    {
        // .NET 7+
        ObjectDisposedException.ThrowIf(_disposed, this);
        _writer.WriteLine(line);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _writer.Dispose();
        _disposed = true;
    }
}
```

## The dispose pattern for base classes

A class that others can inherit from uses the full pattern. A derived class overrides `Dispose(bool)` to clean up its own resources and then calls the base version. Add a finalizer only if the class itself holds an unmanaged resource, such as a raw handle. Even then, a `SafeHandle` is the better choice, because it has its own finalizer.

```csharp
public class Connection : IDisposable
{
    private bool _disposed;

    public void Dispose()
    {
        Dispose(disposing: true);
        // No finalizer needs to run for this object
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            // Dispose the managed objects this class owns
        }
        // Free unmanaged resources here, if the class owns any
        // directly
        _disposed = true;
    }
}
```

## Writing an async disposable type

Implement `IAsyncDisposable` when the cleanup itself is asynchronous. `DisposeAsync` returns a `ValueTask`.

```csharp
public sealed class Uploader : IAsyncDisposable
{
    private readonly Stream _buffer = new MemoryStream();

    public async ValueTask DisposeAsync()
    {
        await _buffer.FlushAsync();
        await _buffer.DisposeAsync();
    }
}
```

## Rules to remember

- Dispose what you create. Don't dispose an object that someone passed to you, unless the API says you own it.
- Don't create and dispose an `HttpClient` for every request. Reuse one, or use `IHttpClientFactory`, as shown in [Asynchronous programming](#asynchronous-programming).
- In ASP.NET Core and other apps with dependency injection, the container disposes the services it creates. Don't dispose them yourself.
- The `using` statement works with any `ref struct` that has a public `Dispose` method, even without the interface (C# 8+).

**Additional resources:**

- [Implement a Dispose method (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/implementing-dispose)
- [Implement a DisposeAsync method (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/implementing-disposeasync)
- [using statement (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/using)
