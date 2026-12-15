namespace Shipping;

public static class Dispatcher
{
    public static void MarkShipped(Order? order)
    {
        if (order is not null)
        {
            order.Status = "Shipped";
        }
    }

    public static void Relocate(Order? order, string city)
    {
        if (order?.Address is not null)
        {
            order.Address.City = city;
        }
    }
}
