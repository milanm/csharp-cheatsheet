namespace Accounts;

public static class AccountUpdates
{
    public static void SetCountry(Account? account, string country)
    {
        if (account?.Billing is { } billing)
        {
            billing.Country = country;
        }
    }
}
