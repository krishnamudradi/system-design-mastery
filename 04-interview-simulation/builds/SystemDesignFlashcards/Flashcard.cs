namespace SystemDesignFlashcards;

/// <summary>
/// A single flashcard with spaced repetition state.
/// Uses a simplified SM-2 algorithm (SuperMemo 2).
///
/// SM-2 Algorithm:
///   - EaseFactor (EF): starts at 2.5, adjusted by recall quality
///   - Interval: days until next review
///     * After score >= 4: interval *= EF (exponential growth)
///     * After score <= 2: interval resets to 1 (relearn)
///     * After score == 3: interval stays same (no growth)
///   - EF adjustment: EF += 0.1 - (5-q)*(0.08 + (5-q)*0.02)
///     EF minimum: 1.3 (prevents near-infinite review if struggling)
/// </summary>
public sealed class Flashcard
{
    public string Question   { get; init; } = string.Empty;
    public string Answer     { get; init; } = string.Empty;
    public DateTimeOffset NextReview  { get; set; } = DateTimeOffset.UtcNow;
    public int    Interval   { get; set; } = 1;   // days
    public double EaseFactor { get; set; } = 2.5; // SM-2 default

    /// <summary>Apply SM-2 algorithm given a recall quality score 1–5.</summary>
    public void ApplySM2(int quality)
    {
        if (quality < 1 || quality > 5)
            throw new ArgumentOutOfRangeException(nameof(quality), "Quality must be 1–5.");

        if (quality <= 2)
        {
            // Failed: reset to relearn
            Interval = 1;
        }
        else if (quality == 3)
        {
            // Hard: no interval growth
            Interval = Math.Max(1, Interval);
        }
        else
        {
            // Good or Easy: grow interval
            Interval = Interval <= 1
                ? (quality >= 5 ? 4 : 2)         // First two reviews: 1d -> 2d or 4d
                : (int)Math.Round(Interval * EaseFactor);
        }

        // Adjust ease factor (SM-2 formula)
        double q = quality;
        EaseFactor += 0.1 - (5 - q) * (0.08 + (5 - q) * 0.02);
        EaseFactor  = Math.Max(1.3, EaseFactor); // minimum EF = 1.3

        NextReview = DateTimeOffset.UtcNow.AddDays(Interval);
    }

    public bool IsDue => DateTimeOffset.UtcNow >= NextReview;
}
