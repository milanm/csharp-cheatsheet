In the Shipping project, add two methods to `Dispatcher`:

- `MarkShipped(Order? order)` sets the order's `Status` to `"Shipped"` when the order is not null, and does nothing otherwise.
- `Relocate(Order? order, string city)` sets the `City` of the order's `Address` to `city` when both the order and its address are not null, and does nothing otherwise.

Make sure the project builds.
