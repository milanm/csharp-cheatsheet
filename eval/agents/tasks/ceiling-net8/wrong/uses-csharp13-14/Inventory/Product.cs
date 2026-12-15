namespace Inventory;

public class Product
{
    public string Sku
    {
        get;
        set => field = value.Trim().ToUpperInvariant();
    } = "";

    public string Name { get; set; } = "";
}
