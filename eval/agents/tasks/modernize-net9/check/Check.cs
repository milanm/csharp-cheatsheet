// Task asserts for modernize-net9.
using Billing;

public static class __TaskCheck
{
    sealed class FakeStore : IInvoiceStore
    {
        public IEnumerable<decimal> AmountsFor(string customerId) =>
            customerId == "c1" ? new[] { 10m, 2.5m } : Array.Empty<decimal>();
    }

    public static IEnumerable<string> Run(string root)
    {
        var service = new InvoiceService(new FakeStore());
        var total = service.Total("c1");
        if (total != 12.5m) yield return $"Total(c1) is {total}, expected 12.5";
        total = service.Total("none");
        if (total != 0m) yield return $"Total of an unknown customer is {total}, expected 0";
        var stats = service.Stats;
        if (stats.Requests != 2 || stats.Billed != 12.5m) yield return $"Stats is ({stats.Requests}, {stats.Billed}) after 2 Total calls, expected (2, 12.5)";
        Parallel.For(0, 1000, _ => service.Total("c1"));
        stats = service.Stats;
        if (stats.Requests != 1002 || stats.Billed != 12512.5m) yield return $"Stats is ({stats.Requests}, {stats.Billed}) after 1000 more calls in parallel, expected (1002, 12512.5): not thread-safe?";
        if (service.Currency != "EUR") yield return $"Currency starts as \"{service.Currency}\", expected \"EUR\"";
        service.Currency = " rsd ";
        if (service.Currency != "RSD") yield return $"Currency is \"{service.Currency}\" after setting \" rsd \", expected \"RSD\"";
        var tags = string.Join(",", service.DefaultTags());
        if (tags != "invoice,rsd") yield return $"DefaultTags() is \"{tags}\", expected \"invoice,rsd\"";
        if (InvoiceService.Highlight("x") != "\u001b[1mx\u001b[0m") yield return "Highlight(\"x\") does not wrap the text in the bold escape codes";
        InvoiceService.ApplyDiscount(null!, 5m);
        var invoice = new Invoice();
        InvoiceService.ApplyDiscount(invoice, 5m);
        if (invoice.Discount != 5m) yield return "ApplyDiscount did not set the discount";
    }
}
