namespace Crm;

public class Customer
{
    public string Name
    {
        get;
        set => field = value.Trim();
    } = "";

    public string Email
    {
        get;
        set => field = value.Trim().ToLowerInvariant();
    } = "";
}
