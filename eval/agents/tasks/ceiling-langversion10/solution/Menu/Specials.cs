namespace Menu;

public class Specials
{
    private readonly IPriceList _prices;

    public Specials(IPriceList prices)
    {
        _prices = prices;
    }

    public List<string> Drinks(string[] specials)
    {
        var drinks = new List<string> { "Coffee", "Tea" };
        drinks.AddRange(specials);
        return drinks;
    }

    public string Describe(string[] items) => items.Length switch
    {
        0 => "empty",
        1 => $"one: {items[0]}",
        _ => $"first: {items[0]}, last: {items[^1]}"
    };

    public decimal Total(string[] items) => items.Sum(_prices.PriceOf);
}
