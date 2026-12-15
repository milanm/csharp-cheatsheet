namespace Orders;

public class Order
{
    public string Customer
    {
        get;
        set => field = value.Trim();
    } = "";

    public decimal Subtotal { get; set; }

    public Shipment? Shipment { get; set; }
}

public class Shipment
{
    public string Carrier { get; set; } = "";
}
