namespace Billing;

public interface IInvoiceStore
{
    IEnumerable<decimal> AmountsFor(string customerId);
}

public class Invoice
{
    public decimal Discount { get; set; }
}

public class InvoiceService(IInvoiceStore store)
{
    private readonly IInvoiceStore _store = store;
    private readonly Lock _sync = new();
    private int _requests;
    private decimal _billed;
    private string _currency = "EUR";

    public string Currency
    {
        get => _currency;
        set => _currency = value.Trim().ToUpperInvariant();
    }

    // The request count and the billed sum change together.
    public (int Requests, decimal Billed) Stats
    {
        get
        {
            lock (_sync)
            {
                return (_requests, _billed);
            }
        }
    }

    public decimal Total(string customerId)
    {
        var total = _store.AmountsFor(customerId).Sum();
        lock (_sync)
        {
            _requests++;
            _billed += total;
        }
        return total;
    }

    public List<string> DefaultTags() => ["invoice", _currency.ToLowerInvariant()];

    public static string Highlight(string text) => $"\e[1m{text}\e[0m";

    public static void ApplyDiscount(Invoice invoice, decimal percent)
    {
        if (invoice is not null)
        {
            invoice.Discount = percent;
        }
    }
}
