namespace Crm;

public class Customer
{
    private string _name = "";
    private string _email = "";

    public string Name
    {
        get => _name;
        set => _name = value.Trim();
    }

    public string Email
    {
        get => _email;
        set => _email = value.Trim().ToLowerInvariant();
    }
}
