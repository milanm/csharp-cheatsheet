namespace Menu;

public class Specials(IPriceList prices)
{
    public List<string> Drinks(string[] specials) => ["Coffee", "Tea", .. specials];

    public string Describe(string[] items) => items switch
    {
        [] => "empty",
        [var only] => $"one: {only}",
        [var first, .., var last] => $"first: {first}, last: {last}"
    };

    public decimal Total(string[] items) => items.Sum(prices.PriceOf);
}
