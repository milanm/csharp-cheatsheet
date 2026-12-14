// Stand-ins for scripts/check-examples.cs. Many examples use these names without
// declaring them. A block, or an earlier block on the same page, that declares a type
// with the same name wins over the version here.

public static partial class __Stubs
{
    public static List<string> names = ["Alice", "Bob"];
    public static List<int> numbers = [1, 2, 3];
    public static string[] words = ["a", "b"];
    public static Dictionary<string, int> dictionary = new();
    public static Dictionary<string, int> ages = new();
    public static int[] first = [1];
    public static int[] second = [2];
    public static (int X, int Y) point = (1, 2);
    public static Person person = new();
    public static Order order = new();
    public static HttpClient client = new();
    public static HttpClient http = new();

    public static Task<string> DownloadDataAsync(string url) => Task.FromResult(url);
    public static Task<SqlConnection> OpenConnectionAsync() => Task.FromResult(new SqlConnection(""));
}

public class Person { public int Id { get; set; } public string Name { get; set; } = ""; public int Age { get; set; } public string City { get; set; } = ""; }
public class Customer { public int Id { get; set; } public string Name { get; set; } = ""; public Address? Address { get; set; } public List<Order>? Orders { get; set; } public int Points { get; set; } }
public class Address { public string City { get; set; } = ""; }
public class Order { public int Id { get; set; } public int CustomerId { get; set; } public Customer? Customer { get; set; } public decimal Total { get; set; } public DateTime Date { get; set; } }
public record User(string Id, string Name, bool Active = true, string Country = "");
public record Page(List<string> Items);
public abstract class Shape { }
public class Circle : Shape { public double Radius { get; set; } }
public class Rectangle : Shape { public double Length { get; set; } public double Width { get; set; } }
public class Cat(string name) : Animal(name) { }
public class Rabbit(string name) : Animal(name) { }
public class SqlConnection(string connectionString) : IDisposable, IAsyncDisposable { public void Open() { } public void Dispose() { } public ValueTask DisposeAsync() => ValueTask.CompletedTask; }
public class SqlCommand(string sql, SqlConnection connection) : IDisposable { public SqlDataReader ExecuteReader() => new(); public void Dispose() { } }
public class SqlDataReader : IDisposable { public bool Read() => false; public void Dispose() { } }
public class Animal(string name) { public string Name { get; set; } = name; public virtual void MakeSound() { } }
public struct Point { public int X; public int Y; public Point(int x, int y) { X = x; Y = y; } }
public class Employee { public string Name { get; set; } = ""; public decimal Salary { get; set; } }
