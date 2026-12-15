In the Scheduling project, add an `IsWeekend` property to `DateOnly` that callers use as `day.IsWeekend` (a property, not a method call). Put it in a new static class `DateOnlyExtensions` in the `Scheduling` namespace.

Then use it in `Shifts.PayRate`. Make sure the project builds.
