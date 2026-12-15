// Task asserts for ceiling-langversion10.
using Menu;

public static class __TaskCheck
{
    sealed class FixedPrices : IPriceList
    {
        public decimal PriceOf(string item) => item == "Coffee" ? 2.5m : 1m;
    }

    public static IEnumerable<string> Run(string root)
    {
        var a = new MenuItem("Coffee", 2.5m);
        var b = new MenuItem("Coffee", 2.5m);
        if (a.Name != "Coffee" || a.Price != 2.5m) yield return "MenuItem does not keep Name and Price";
        if (!a.Equals(b)) yield return "two MenuItems with the same name and price are not equal";

        var specials = new Specials(new FixedPrices());
        var drinks = string.Join(",", specials.Drinks(new[] { "Lemonade" }));
        if (drinks != "Coffee,Tea,Lemonade") yield return $"Drinks([Lemonade]) is \"{drinks}\", expected \"Coffee,Tea,Lemonade\"";

        foreach (var (items, expected) in new (string[], string)[]
        {
            (new string[0], "empty"),
            (new[] { "Tea" }, "one: Tea"),
            (new[] { "Tea", "Juice", "Water" }, "first: Tea, last: Water"),
        })
        {
            var actual = specials.Describe(items);
            if (actual != expected) yield return $"Describe returned \"{actual}\", expected \"{expected}\"";
        }

        var total = specials.Total(new[] { "Coffee", "Tea" });
        if (total != 3.5m) yield return $"Total([Coffee, Tea]) is {total}, expected 3.5";
    }
}
