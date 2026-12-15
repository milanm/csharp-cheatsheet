In the Accounts project, make `Account.Owner` trim surrounding whitespace on every assignment. Keep it a settable property that starts as an empty string.

Then add a static class `AccountUpdates` with a method `SetCountry(Account? account, string country)` that sets the account's billing `Country` only when the account and its `Billing` address are not null.

Write it in the most modern C# this project allows. Make sure the project builds.
