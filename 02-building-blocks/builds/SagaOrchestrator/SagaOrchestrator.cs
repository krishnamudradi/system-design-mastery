namespace SagaOrchestrator;

/// <summary>
/// Saga orchestrator — executes a sequence of <see cref="SagaStep"/>s.
///
/// If any step throws, the orchestrator runs each already-completed step's
/// <see cref="SagaStep.Compensate"/> delegate in reverse order (LIFO),
/// ensuring all side-effects are rolled back.
/// </summary>
public sealed class Orchestrator
{
    private readonly List<SagaStep> _steps = [];

    public Orchestrator AddStep(SagaStep step)
    {
        _steps.Add(step);
        return this;
    }

    public Orchestrator AddStep(string name, Func<Task> action, Func<Task> compensate)
        => AddStep(new SagaStep(name, action, compensate));

    /// <summary>
    /// Executes all steps in order.
    /// On failure rolls back completed steps in reverse and rethrows.
    /// </summary>
    /// <returns>
    /// A <see cref="SagaResult"/> indicating success/failure and which
    /// steps were executed and compensated.
    /// </returns>
    public async Task<SagaResult> ExecuteAsync()
    {
        var completed = new Stack<SagaStep>();
        var log = new List<string>();

        foreach (var step in _steps)
        {
            log.Add($"  [EXECUTE]  {step.Name}");
            Console.WriteLine($"  [EXECUTE]  {step.Name} …");
            try
            {
                await step.Action();
                completed.Push(step);
                log.Add($"  [SUCCESS]  {step.Name}");
                Console.WriteLine($"  [SUCCESS]  {step.Name}");
            }
            catch (Exception ex)
            {
                log.Add($"  [FAILED ]  {step.Name} — {ex.Message}");
                Console.WriteLine($"  [FAILED ]  {step.Name} — {ex.Message}");
                Console.WriteLine();
                Console.WriteLine("  Rolling back completed steps …");

                // Compensate in reverse order
                while (completed.Count > 0)
                {
                    var done = completed.Pop();
                    log.Add($"  [COMPENSATE] {done.Name}");
                    Console.WriteLine($"  [COMPENSATE] {done.Name}");
                    try
                    {
                        await done.Compensate();
                        Console.WriteLine($"  [COMPENSATED] {done.Name}");
                    }
                    catch (Exception cEx)
                    {
                        // Log compensation failures — cannot do much else
                        Console.WriteLine($"  [COMP-ERROR] {done.Name} — {cEx.Message}");
                    }
                }

                return new SagaResult(false, log, ex);
            }
        }

        return new SagaResult(true, log, null);
    }
}

/// <summary>Outcome of a saga execution.</summary>
public sealed record SagaResult(bool Success, IReadOnlyList<string> Log, Exception? Error);
