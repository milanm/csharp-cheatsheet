# Null and undefined

C# has one empty value, `null`, and no `undefined`. When you turn on nullable reference types, the compiler tracks which values can be `null`. This works like `strictNullChecks` in TypeScript. The operators you use every day are the same: `?.`, `??`, `??=`, and `!`.

## Nullable types

<div class="pair">

```ts title="TypeScript"
function findUser(id: string): User | undefined {
  return users.find(u => u.id === id);
}

const user = findUser("42");
console.log(user?.name ?? "unknown");
```

```csharp title="C#"
User? FindUser(string id)
{
    return users.FirstOrDefault(u => u.Id == id);
}

var user = FindUser("42");
Console.WriteLine(user?.Name ?? "unknown");
```

</div>

`User?` means "a `User` or `null`". Without the `?`, the compiler warns when a `null` can end up in the variable. New .NET projects turn this on with `<Nullable>enable</Nullable>` in the project file. The checks are warnings. To make them stop the build, as `tsc` does, add `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

## No truthiness

<div class="pair">

```ts title="TypeScript"
if (user) {
  console.log(user.name);
}

if (!items.length) {
  console.log("empty");
}
```

```csharp title="C#"
if (user is not null)
{
    Console.WriteLine(user.Name);
}

if (items.Count == 0)
{
    Console.WriteLine("empty");
}
```

</div>

An `if` in C# needs a `bool`. `if (user)` and `if (items.Count)` do not compile, so `0`, `""`, and `null` never count as `false` by accident. After the `is not null` check, the compiler knows `user` is not `null`, the same narrowing you get in TypeScript.

## Optional and required properties

<div class="pair">

```ts title="TypeScript"
interface Options {
  timeout?: number;
  retries: number;
}

const options: Options = { retries: 3 };
```

```csharp title="C#"
var options = new Options { Retries = 3 };

public class Options
{
    public int? Timeout { get; init; }
    public required int Retries { get; init; }
}
```

</div>

`required` (C# 11+) makes the compiler reject an object initializer that leaves the property out. `init` means the property can be set only while the object is created.

## Optional parameters

<div class="pair">

```ts title="TypeScript"
function connect(host: string, port = 443, timeout?: number) {
  // ...
}

connect("example.com");
connect("example.com", 8080);
connect("example.com", undefined, 30);
```

```csharp title="C#"
void Connect(string host, int port = 443, int? timeout = null)
{
    // ...
}

Connect("example.com");
Connect("example.com", 8080);
Connect("example.com", timeout: 30);   // Named argument
```

</div>

Named arguments let you skip parameters in the middle, so you never pass a placeholder value.

## Default values

<div class="pair">

```ts title="TypeScript"
let count: number;          // undefined until assigned
const settings = loadSettings();
settings.theme ??= "dark";
```

```csharp title="C#"
int count = default;        // 0
var settings = LoadSettings();
settings.Theme ??= "dark";
```

</div>

Fields start at their default value: `0` for numbers, `false` for `bool`, and `null` for objects. A local variable must be assigned before you read it, or the code does not compile.

## Assignment through `?.`

<div class="pair">

```ts title="TypeScript"
if (customer) {
  customer.order = order;   // No ?. on the left side
}
```

```csharp title="C#"
customer?.Order = order;    // C# 14+: runs only if customer is not null
```

</div>

## Nullable value types

`int?` and `string?` look the same, but they work differently. `string?` is only a note for the compiler, and the value is a normal `string` reference. `int?` is a real wrapper type, `Nullable<int>`, with `HasValue` and `Value` properties.

```csharp
int? age = null;
if (age.HasValue)
{
    Console.WriteLine(age.Value + 1);
}

int years = age ?? 0;
```

See [Nullable types](../08-data-types.md#nullable-types) in the main cheat sheet.
