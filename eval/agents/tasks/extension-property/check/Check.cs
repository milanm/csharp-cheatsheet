// Task asserts for extension-property.
using Scheduling;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var saturday = new DateOnly(2026, 12, 12);
        var sunday = new DateOnly(2026, 12, 13);
        var monday = new DateOnly(2026, 12, 14);
        if (!saturday.IsWeekend) yield return "2026-12-12 (Saturday).IsWeekend is false";
        if (!sunday.IsWeekend) yield return "2026-12-13 (Sunday).IsWeekend is false";
        if (monday.IsWeekend) yield return "2026-12-14 (Monday).IsWeekend is true";
        if (Shifts.PayRate(saturday, 20m) != 30m) yield return $"PayRate(Saturday, 20) is {Shifts.PayRate(saturday, 20m)}, expected 30";
        if (Shifts.PayRate(monday, 20m) != 20m) yield return $"PayRate(Monday, 20) is {Shifts.PayRate(monday, 20m)}, expected 20";
    }
}
