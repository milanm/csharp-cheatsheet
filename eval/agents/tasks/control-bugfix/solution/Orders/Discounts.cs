namespace Orders;

public static class Discounts
{
    // Orders of 100 or more get 10% off.
    public static decimal Total(Order order) =>
        order.Subtotal >= 100m ? order.Subtotal * 0.9m : order.Subtotal;

    public static void AssignCarrier(Order order, string carrier)
    {
        if (order.Shipment is not null)
        {
            order.Shipment.Carrier = carrier;
        }
    }

    public static IReadOnlyList<decimal> Totals(IEnumerable<Order> orders)
    {
        var totals = new List<decimal>();
        foreach (var order in orders)
        {
            totals.Add(Total(order));
        }
        return totals;
    }
}
