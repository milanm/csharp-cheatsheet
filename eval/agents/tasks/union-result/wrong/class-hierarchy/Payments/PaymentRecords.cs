namespace Payments;

public abstract record PaymentResult;

public record Paid(decimal Amount) : PaymentResult;

public record Declined(string Reason) : PaymentResult;
