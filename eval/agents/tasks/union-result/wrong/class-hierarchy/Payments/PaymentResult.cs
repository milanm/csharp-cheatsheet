using System.Globalization;

namespace Payments;

public static class PaymentText
{
    public static string Describe(PaymentResult result) =>
        result switch
        {
            Paid paid => $"Paid {paid.Amount.ToString("0.00", CultureInfo.InvariantCulture)}",
            Declined declined => $"Declined: {declined.Reason}",
            _ => throw new ArgumentException("Unknown result")
        };
}
