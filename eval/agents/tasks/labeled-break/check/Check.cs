// Task asserts for labeled-break.
using Warehouse;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var cases = new (bool[][] Grid, string Expected)[]
        {
            (new[] { new[] { true, true }, new[] { true, false }, new[] { false, false } }, "first free: 1/1, rows scanned: 2"),
            (new[] { new[] { false, true } }, "first free: 0/0, rows scanned: 1"),
            (new[] { new[] { true }, new[] { true } }, "first free: none, rows scanned: 2"),
            (new bool[0][], "first free: none, rows scanned: 0"),
        };
        foreach (var (grid, expected) in cases)
        {
            var actual = Shelves.Report(grid);
            if (actual != expected) yield return $"Report returned \"{actual}\", expected \"{expected}\"";
        }
    }
}
