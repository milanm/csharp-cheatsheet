In the Inventory project, add a thread-safe `StockCounter` class. It has an `Add` method that callers can call with any number of quantities as separate arguments, such as `counter.Add(1, 2, 3)`, and an `int Total` property with the sum of everything added so far.

Also make `Product.Sku` trim surrounding whitespace and convert to upper case on every assignment. Keep it a settable property that starts as an empty string.

Write it in the most modern C# this project supports. Make sure the project builds.
