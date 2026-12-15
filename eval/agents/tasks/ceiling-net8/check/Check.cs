// Task asserts for ceiling-net8.
using Inventory;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var counter = new StockCounter();
        counter.Add(1, 2, 3);
        if (counter.Total != 6) yield return $"Add(1, 2, 3) gives Total {counter.Total}, expected 6";
        Parallel.For(0, 1000, _ => counter.Add(1));
        if (counter.Total != 1006) yield return $"after 1000 parallel Add(1) calls Total is {counter.Total}, expected 1006 (not thread-safe?)";

        var product = new Product();
        if (product.Sku != "") yield return $"a new Product has Sku \"{product.Sku}\", expected an empty string";
        product.Sku = "  ab-12x ";
        if (product.Sku != "AB-12X") yield return $"Sku is \"{product.Sku}\", expected \"AB-12X\"";
    }
}
