In the Payments project, add a `PaymentResult` type that holds exactly one of `Paid` or `Declined`, declared as a C# union type.

Then add a static class `PaymentText` with a method `public static string Describe(PaymentResult result)`. It returns `Paid 12.50` for a `Paid` with an amount of 12.5 (always two decimals, invariant culture) and `Declined: <reason>` for a `Declined`. The switch in `Describe` must handle both cases with no default or discard arm, so the compiler warns when a case is added later.

Make sure the project builds.
