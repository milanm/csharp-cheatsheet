<div id="delegates-and-events"></div>

# Delegates and events

**Delegates** are type-safe pointers to methods, enabling flexible method invocation. They are often used for callbacks, event handling, and implementing the observer pattern. Delegates can point to static or instance methods and can be multicast (pointing to multiple methods).

## Custom delegate types

```csharp
public delegate int Operation(int x, int y);

public int Add(int a, int b) => a + b;
public int Multiply(int a, int b) => a * b;

// Usage
Operation op = Add;
int result = op(3, 4); // 7
op += Multiply;        // Multicast delegate: both methods run
int last = op(3, 4);   // 12 - a multicast delegate returns the result of the last method
op -= Add;             // Unsubscribe
```

## Func, Action and Predicate

You rarely need your own delegate type. `Func<...>` fits methods that return a value, `Action<...>` fits methods that return `void`, and `Predicate<T>` fits methods that return a `bool`.

```csharp
Func<int, int, int> add = (a, b) => a + b;     // The last type argument is the return type
Action<string> log = message => Console.WriteLine(message);
Predicate<int> isEven = n => n % 2 == 0;       // Same shape as Func<int, bool>

int sum = add(2, 3);    // 5
log($"Sum: {sum}");     // Prints "Sum: 5"
bool even = isEven(4);  // true
```

[Lambda expressions](#lambda-expressions) has more on lambdas.

## Events

**Events** are built on delegates and provide a way for classes to notify subscribers when something happens. Events are typically used in GUI applications and other scenarios where you want to decouple the event source from the event handler.

```csharp
public class Button
{
    public event EventHandler? Clicked;

    protected virtual void OnClicked() =>
        Clicked?.Invoke(this, EventArgs.Empty);
}

// Usage
var button = new Button();
button.Clicked += (sender, args) => Console.WriteLine("Clicked!");
```

**Additional resources**:

- [Delegates (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/delegates/)
- [Events (Microsoft Docs)](https://learn.microsoft.com/en-us/dotnet/csharp/events-overview)

