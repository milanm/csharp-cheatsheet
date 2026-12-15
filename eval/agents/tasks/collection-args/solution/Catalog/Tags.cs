namespace Catalog;

public static class Tags
{
    public static HashSet<string> Create(IEnumerable<string> tags) =>
        [with(StringComparer.OrdinalIgnoreCase), .. tags, "all"];
}
