namespace Accounts;

public class Account
{
    public string Owner { get; set; } = "";

    public Address? Billing { get; set; }
}

public class Address
{
    public string Country { get; set; } = "";
}
