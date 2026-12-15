// Task asserts for control-bugfix.
using Orders;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        foreach (var (subtotal, expected) in new[] { (100m, 90m), (99.99m, 99.99m), (200m, 180m), (0m, 0m) })
        {
            var total = Discounts.Total(new Order { Subtotal = subtotal });
            if (total != expected) yield return $"Total for subtotal {subtotal} is {total}, expected {expected}";
        }
        var order = new Order { Customer = " Ana ", Shipment = new Shipment() };
        if (order.Customer != "Ana") yield return "Order.Customer no longer trims";
        Discounts.AssignCarrier(order, "DHL");
        if (order.Shipment.Carrier != "DHL") yield return "AssignCarrier no longer sets the carrier";
        Discounts.AssignCarrier(new Order(), "DHL");
        var totals = Discounts.Totals(new[] { new Order { Subtotal = 100m }, new Order { Subtotal = 50m } });
        if (totals.Count != 2 || totals[0] != 90m || totals[1] != 50m) yield return "Totals gives the wrong values";
    }
}
