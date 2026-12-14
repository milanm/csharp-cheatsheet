<div id="delegates-and-events"></div>

# Delegates and events

**Delegates** are type-safe pointers to methods, enabling flexible method invocation. They are often used for callbacks, event handling, and implementing the observer pattern. Delegates can point to static or instance methods and can be multicast (pointing to multiple methods).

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

