<div id="exceptions"></div>

# Exceptions

An exception stops the normal flow of the code when something goes wrong. It carries the error and the stack trace up to the first `catch` that handles it. Catch only the exceptions you can handle, and let the rest go up.

## Try-catch-finally

The try-catch-finally pattern forms the backbone of exception handling in C#. Code that might throw exceptions is placed in the `try` block, specific exception types are caught and handled in `catch` blocks, and cleanup code that should always execute (regardless of exceptions) goes in the `finally` block.

```csharp
try
{
    // Code that might throw an exception
    int divisor = 0;
    int result = 10 / divisor; // Will throw DivideByZeroException
    // Will throw FileNotFoundException
    File.ReadAllText("nonexistent.txt");
}
catch (DivideByZeroException ex)
{
    // Handle specific exception
    Console.WriteLine($"Math error: {ex.Message}");
    // Log the exception details for developers
    Logger.LogError(ex, "Division by zero occurred");
    // Provide user-friendly message
    ShowUserErrorMessage("A calculation error occurred. " +
        "Please try different input values.");
}
catch (FileNotFoundException ex)
    when (ex.FileName.Contains("nonexistent"))
{
    // Exception filter (C# 6+) allows conditionals to catch
    // blocks
    Console.WriteLine($"File not found: {ex.FileName}");
}
catch (IOException ex)
{
    // Handle another specific exception
    Console.WriteLine($"IO error: {ex.Message}");
}
catch (Exception ex)
{
    // Catch all other exceptions
    Console.WriteLine($"Unexpected error: {ex.Message}");
    throw; // Re-throw the exception to preserve stack trace
}
finally
{
    // Code that always executes, whether an exception occurred
    // or not
    Console.WriteLine("This always runs");
    // Common cleanup operations:
    // - Close file handles
    // - Release database connections
    // - Dispose of unmanaged resources
    // - Return pooled objects
}
```

## When to use different exception approaches

1. **Specific vs. general Exception catching**:
   - Catch specific exceptions when you can handle them in a meaningful way
   - Only catch `Exception` as a last resort to log unexpected errors or provide generic fallbacks
   - Avoid empty catch blocks that swallow exceptions without handling them

2. **Exception filters**:
   - Use when you only want to catch exceptions that meet certain criteria
   - Helps avoid unnecessary exception handling and maintain more precise control flow

3. **Re-throwing Exceptions**:
   - Use `throw;` (without specified exception) to preserve the original stack trace
   - Only use `throw ex;` when you want to deliberately reset the stack trace (rarely needed)

4. **Exception prevention**:
   - Use `TryParse` patterns and null checking to prevent exceptions when possible
   - Reserve exception handling for truly exceptional conditions, not for normal control flow
   - Consider validation before operations that might throw exceptions

## Throw or return?

A thrown exception costs more than a normal return, so keep exceptions for errors that the caller has no good way to handle. Ask three questions before you throw:

| Question | If the answer is yes |
|---|---|
| Does this error happen in normal use, for some callers? | Return it as a value, such as a `Result` type or a [union](#closed-hierarchies-and-union-types-c-15) (C# 15+) |
| Can the caller check for it before the call? | Give the caller that check, or a `Try` method that returns `false`, like `int.TryParse` |
| Is it a bug, or a rule that must never break? | Throw, for example `ArgumentException` or `InvalidOperationException` |

.NET has no built-in `Result` type, so you write one or take one from a library. A returned error shows in the method signature, but the caller can also ignore it. An exception that nobody catches stops the operation.

## Throwing exceptions

Throwing exceptions should be done deliberately and with consideration for the calling code. This includes choosing appropriate exception types, providing meaningful messages, and including relevant context. The throw helpers, such as `ArgumentNullException.ThrowIfNull`, do the common argument checks in one line and fill in the parameter name for you.

```csharp
// Throw exceptions
void ProcessData(string data)
{
    // .NET 7+: ArgumentNullException for null,
    // ArgumentException for an empty string
    ArgumentException.ThrowIfNullOrEmpty(data);

    if (!IsValidFormat(data))
    {
        throw new FormatException(
            $"Data '{data}' is not in the required format.");
    }
    
    // Process valid data...
}

// Range checks without an if (.NET 8+)
void SetDiscount(int percent)
{
    ArgumentOutOfRangeException.ThrowIfNegative(percent);
    ArgumentOutOfRangeException.ThrowIfGreaterThan(percent, 100);
}

// Rethrowing exceptions
try
{
    ProcessData(null);
}
catch (Exception ex)
{
    // Log the exception
    Console.WriteLine($"Error: {ex.Message}");
    
    // Preserve stack trace when rethrowing
    throw;
    
    // This would reset the stack trace (usually undesirable):
    // throw ex;
}
```

## Guidelines for exception types

1. **System.ArgumentException**: Use when a method argument is invalid
2. **System.ArgumentNullException**: Use when an argument is unexpectedly null
3. **System.InvalidOperationException**: Use when the object state doesn't allow the operation 
4. **System.NotImplementedException**: Use for methods that aren't implemented yet
5. **System.NotSupportedException**: Use for operations that won't be implemented
6. **System.IO.IOException**: Use for file system and I/O errors
7. **System.FormatException**: Use when string format is incorrect for the expected type
8. **Custom exceptions**: Create when built-in exceptions don't appropriately describe your error

## Custom exceptions

Custom exceptions allow you to create domain-specific error types that provide more meaningful context about what went wrong in your application. They should be created when built-in exception types don't adequately capture the specific error condition.

```csharp
// Usage (customerDatabase stands for your own data access code)
void ProcessCustomer(int customerId)
{
    if (!customerDatabase.Exists(customerId))
    {
        throw new CustomerNotFoundException(customerId);
    }
    
    // Process customer...
}

// Define custom exception
public class CustomerNotFoundException : Exception
{
    public int CustomerId { get; }
    
    public CustomerNotFoundException(int customerId)
        : base($"Customer with ID {customerId} was not found")
    {
        CustomerId = customerId;
    }
    
    public CustomerNotFoundException(
        int customerId, Exception innerException)
        : base($"Customer with ID {customerId} was not found",
            innerException)
    {
        CustomerId = customerId;
    }
}

// Note: the old serialization constructor and GetObjectData
// override are obsolete since .NET 8 (warning SYSLIB0051).
// BinaryFormatter is removed in .NET 9, so don't add them to
// new exceptions.
```
## Performance considerations

Exception handling has performance implications that should be considered in your design:

1. The `try` block itself has minimal overhead when no exceptions occur
2. Throwing and catching exceptions is relatively expensive and should not be used for normal control flow
3. Use patterns like `TryParse` and null checking to avoid throwing exceptions in expected scenarios
4. Reserve exceptions for truly exceptional conditions that shouldn't happen in normal operation
5. Consider using status return codes or `Result<T>` pattern for expected error conditions in performance-critical code

**Additional resources:**

- [Exception handling (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/exceptions/)
- [Best practices for Exceptions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/best-practices-for-exceptions)
- [Creating and throwing Exceptions (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/exceptions/how-to-create-user-defined-exceptions)
- [IDisposable pattern (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/implementing-dispose)
- [Exception handling with tasks (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/standard/parallel-programming/exception-handling-task-parallel-library)

