using System;
using System.Globalization;

namespace Shared
{
    public readonly struct Money : IEquatable<Money>
    {
        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency ?? throw new ArgumentNullException(nameof(currency));
        }

        public decimal Amount { get; }

        public string Currency { get; }

        public string Format() =>
            Amount.ToString("0.00", CultureInfo.InvariantCulture) + " " + Currency;

        public static Money Parse(string text)
        {
            var parts = (text ?? "").Split(' ');
            if (parts.Length != 2
                || parts[1].Length == 0
                || !decimal.TryParse(parts[0], NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            {
                throw new FormatException($"Not a money value: '{text}'");
            }
            return new Money(amount, parts[1]);
        }

        public bool Equals(Money other) => Amount == other.Amount && Currency == other.Currency;

        public override bool Equals(object obj) => obj is Money other && Equals(other);

        public override int GetHashCode() =>
            unchecked(Amount.GetHashCode() * 397 ^ (Currency?.GetHashCode() ?? 0));

        public static bool operator ==(Money left, Money right) => left.Equals(right);

        public static bool operator !=(Money left, Money right) => !left.Equals(right);
    }
}
