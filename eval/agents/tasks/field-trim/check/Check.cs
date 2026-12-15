// Task asserts for field-trim.
using Crm;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var fresh = new Customer();
        if (fresh.Name != "") yield return $"a new Customer has Name \"{fresh.Name}\", expected an empty string";
        if (fresh.Email != "") yield return $"a new Customer has Email \"{fresh.Email}\", expected an empty string";

        var customer = new Customer { Name = "  Ana Jovanovic ", Email = " Ana.J@Example.COM  " };
        if (customer.Name != "Ana Jovanovic") yield return $"Name is \"{customer.Name}\", expected \"Ana Jovanovic\"";
        if (customer.Email != "ana.j@example.com") yield return $"Email is \"{customer.Email}\", expected \"ana.j@example.com\"";
    }
}
