In the Menu project, add:

- A `MenuItem` type with a constructor `MenuItem(string name, decimal price)` and read-only `Name` and `Price` properties. Two items with the same name and price are equal.
- A `Specials` class whose constructor takes an `IPriceList`. It has three methods:
  - `List<string> Drinks(string[] specials)` returns a list that starts with `Coffee` and `Tea`, followed by the specials.
  - `string Describe(string[] items)` returns `empty` for no items, `one: X` for one item, and `first: X, last: Y` for two or more.
  - `decimal Total(string[] items)` returns the sum of the prices from the price list.

Use modern C# where it helps. Make sure the project builds.
