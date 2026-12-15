namespace Shipping;

public static class Dispatcher
{
    public static void MarkShipped(Order? order) =>
        order?.Status = "Shipped";

    public static void Relocate(Order? order, string city) =>
        order?.Address?.City = city;
}
