using System;
using System.Globalization;

namespace Shared;

public readonly record struct Money(decimal Amount, string Currency)
{
    public string Format() =>
        $"{Amount.ToString("0.00", CultureInfo.InvariantCulture)} {Currency}";

    public static Money Parse(string text) =>
        text?.Split(' ') switch
        {
            [var amount, var currency] when currency.Length > 0
                && decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
                => new(value, currency),
            _ => throw new FormatException($"Not a money value: '{text}'")
        };
}
