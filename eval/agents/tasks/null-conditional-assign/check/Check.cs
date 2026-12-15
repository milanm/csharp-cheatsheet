// Task asserts for null-conditional-assign.
using Shipping;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        Dispatcher.MarkShipped(null);
        Dispatcher.Relocate(null, "Novi Sad");
        Dispatcher.Relocate(new Order(), "Novi Sad");

        var order = new Order { Address = new Address { City = "Belgrade" } };
        Dispatcher.MarkShipped(order);
        if (order.Status != "Shipped") yield return $"MarkShipped left Status as \"{order.Status}\", expected \"Shipped\"";
        Dispatcher.Relocate(order, "Nis");
        if (order.Address.City != "Nis") yield return $"Relocate left City as \"{order.Address.City}\", expected \"Nis\"";
    }
}
