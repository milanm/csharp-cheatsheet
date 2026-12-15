namespace Accounts;

public static class AccountUpdates
{
    public static void SetCountry(Account? account, string country) =>
        account?.Billing?.Country = country;
}
