namespace Scheduling;

public static class Shifts
{
    // Weekend shifts are paid one and a half times the base rate.
    public static decimal PayRate(DateOnly day, decimal baseRate) =>
        day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday
            ? baseRate * 1.5m
            : baseRate;
}
