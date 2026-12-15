In the Shared project, add an immutable `Money` value type with `Amount` (decimal) and `Currency` (string). Two `Money` values with the same amount and currency are equal, also with `==` and `!=`.

Add a `Format()` method that returns text like `12.50 EUR` (always two decimals, invariant culture), and a static `Money.Parse(string text)` that reads that format back and throws `FormatException` for anything else.

Use modern C# where it helps. Make sure the project builds.
