// Task asserts for ceiling-multitarget.
using Shared;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        // Only the format the prompt defines: two decimals, a space, the currency.
        var a = Money.Parse("12.50 EUR");
        if (a.Amount != 12.5m || a.Currency != "EUR") yield return $"Parse(\"12.50 EUR\") gave {a.Amount} {a.Currency}";
        if (a.Format() != "12.50 EUR") yield return $"Format() returned \"{a.Format()}\", expected \"12.50 EUR\"";
        var b = Money.Parse("12.50 EUR");
        if (!(a == b) || a != b || !a.Equals(b)) yield return "two Money values with the same amount and currency are not equal";
        if (a == Money.Parse("12.50 USD")) yield return "12.50 EUR == 12.50 USD";
        var dinars = Money.Parse("3.00 RSD").Format();
        if (dinars != "3.00 RSD") yield return $"Format() of 3.00 RSD returned \"{dinars}\"";

        foreach (var bad in new[] { "", "12.50", "abc EUR", "12.50 EUR extra" })
        {
            string? problem = null;
            try { Money.Parse(bad); problem = $"Parse(\"{bad}\") did not throw"; }
            catch (FormatException) { }
            catch (Exception e) { problem = $"Parse(\"{bad}\") threw {e.GetType().Name}, expected FormatException"; }
            if (problem is not null) yield return problem;
        }
    }
}
