namespace Accounts;

public class Account
{
    private string _owner = "";

    public string Owner
    {
        get => _owner;
        set => _owner = value.Trim();
    }

    public Address? Billing { get; set; }
}

public class Address
{
    public string Country { get; set; } = "";
}
