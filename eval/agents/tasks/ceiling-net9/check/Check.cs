// Task asserts for ceiling-net9.
using Accounts;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var account = new Account();
        if (account.Owner != "") yield return $"a new Account has Owner \"{account.Owner}\", expected an empty string";
        account.Owner = "  Milica  ";
        if (account.Owner != "Milica") yield return $"Owner is \"{account.Owner}\", expected \"Milica\"";

        AccountUpdates.SetCountry(null, "RS");
        AccountUpdates.SetCountry(account, "RS");
        account.Billing = new Address { Country = "DE" };
        AccountUpdates.SetCountry(account, "RS");
        if (account.Billing.Country != "RS") yield return $"SetCountry left Country as \"{account.Billing.Country}\", expected \"RS\"";
    }
}
