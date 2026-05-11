namespace EventBus;

/// <summary>Domain events used in the demo.</summary>

public sealed record OrderCreated(
    string OrderId,
    string CustomerId,
    decimal TotalAmount,
    DateTime CreatedAt);

public sealed record UserRegistered(
    string UserId,
    string Email,
    string DisplayName,
    DateTime RegisteredAt);

public sealed record PaymentProcessed(
    string PaymentId,
    string OrderId,
    decimal Amount,
    string Status,   // "Succeeded" | "Failed"
    DateTime ProcessedAt);
