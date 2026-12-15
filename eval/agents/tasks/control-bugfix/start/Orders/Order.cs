namespace Orders;

public class Order
{
    private string _customer = "";

    public string Customer
    {
        get => _customer;
        set => _customer = value.Trim();
    }

    public decimal Subtotal { get; set; }

    public Shipment? Shipment { get; set; }
}

public class Shipment
{
    public string Carrier { get; set; } = "";
}
