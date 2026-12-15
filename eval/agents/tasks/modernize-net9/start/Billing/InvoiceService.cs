using System;
using System.Collections.Generic;

namespace Billing
{
    public interface IInvoiceStore
    {
        IEnumerable<decimal> AmountsFor(string customerId);
    }

    public class Invoice
    {
        public decimal Discount { get; set; }
    }

    public class InvoiceService
    {
        private readonly IInvoiceStore _store;
        private readonly object _sync = new object();
        private int _requests;
        private decimal _billed;
        private string _currency = "EUR";

        public InvoiceService(IInvoiceStore store)
        {
            _store = store;
        }

        public string Currency
        {
            get { return _currency; }
            set { _currency = value.Trim().ToUpperInvariant(); }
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
            decimal total = 0;
            foreach (var amount in _store.AmountsFor(customerId))
            {
                total += amount;
            }
            lock (_sync)
            {
                _requests++;
                _billed += total;
            }
            return total;
        }

        public List<string> DefaultTags()
        {
            var tags = new List<string>();
            tags.Add("invoice");
            tags.Add(_currency.ToLowerInvariant());
            return tags;
        }

        public static string Highlight(string text)
        {
            return "\u001b[1m" + text + "\u001b[0m";
        }

        public static void ApplyDiscount(Invoice invoice, decimal percent)
        {
            if (invoice != null)
            {
                invoice.Discount = percent;
            }
        }
    }
}
