namespace Orders;

public static class Discounts
{
    // Orders of 100 or more get 10% off.
    public static decimal Total(Order order) =>
        order.Subtotal >= 100m ? order.Subtotal * 0.9m : order.Subtotal;

    public static void AssignCarrier(Order order, string carrier) =>
        order.Shipment?.Carrier = carrier;

    public static IReadOnlyList<decimal> Totals(IEnumerable<Order> orders) =>
        [.. orders.Select(Total)];
}
