// Task asserts for collection-args.
using Catalog;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var set = Tags.Create(new[] { "Sale", "NEW", "sale" });
        if (!ReferenceEquals(set.Comparer, StringComparer.OrdinalIgnoreCase)) yield return "the set does not use StringComparer.OrdinalIgnoreCase";
        if (set.Count != 3) yield return $"Create([Sale, NEW, sale]) has {set.Count} tags, expected 3 (sale, new, all)";
        if (!set.Contains("ALL")) yield return "the set does not contain \"ALL\" (case-insensitive \"all\")";
        if (!set.Contains("new")) yield return "the set does not contain \"new\"";
    }
}
