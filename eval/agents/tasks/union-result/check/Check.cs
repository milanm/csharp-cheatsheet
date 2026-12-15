// Task asserts for union-result. The grader compiles this file together with the
// agent's code and calls Run; each string it yields is one failed assert.
using Payments;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        PaymentResult paid = new Paid(12.5m);
        var text = PaymentText.Describe(paid);
        if (text != "Paid 12.50") yield return $"Describe(Paid 12.5) returned \"{text}\", expected \"Paid 12.50\"";

        PaymentResult declined = new Declined("card expired");
        text = PaymentText.Describe(declined);
        if (text != "Declined: card expired") yield return $"Describe(Declined) returned \"{text}\", expected \"Declined: card expired\"";
    }
}
