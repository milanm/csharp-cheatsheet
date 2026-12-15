namespace Payments;

public record Paid(decimal Amount);

public record Declined(string Reason);
