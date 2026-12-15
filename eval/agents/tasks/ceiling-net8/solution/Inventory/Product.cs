namespace Inventory;

public class Product
{
    private string _sku = "";

    public string Sku
    {
        get => _sku;
        set => _sku = value.Trim().ToUpperInvariant();
    }

    public string Name { get; set; } = "";
}
