namespace Shipping;

public class Order
{
    public string Status { get; set; } = "New";

    public Address? Address { get; set; }
}

public class Address
{
    public string City { get; set; } = "";
}
