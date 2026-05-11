namespace SagaOrchestrator;

/// <summary>
/// A single step in a saga.
/// </summary>
/// <param name="Name">Human-readable name for logging.</param>
/// <param name="Action">The forward action to execute.</param>
/// <param name="Compensate">The compensating transaction to undo the action on failure.</param>
public sealed record SagaStep(
    string Name,
    Func<Task> Action,
    Func<Task> Compensate);
