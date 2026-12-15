namespace Catalog;

public static class Tags
{
    public static HashSet<string> Create(IEnumerable<string> tags)
    {
        var set = new HashSet<string>(tags, StringComparer.OrdinalIgnoreCase);
        set.Add("all");
        return set;
    }
}
