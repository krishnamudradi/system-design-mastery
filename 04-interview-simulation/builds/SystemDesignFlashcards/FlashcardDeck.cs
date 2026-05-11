namespace SystemDesignFlashcards;

using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// A deck of flashcards loaded from embedded JSON. Tracks review state in memory.
/// </summary>
public sealed class FlashcardDeck
{
    private readonly List<Flashcard> _cards;

    private FlashcardDeck(List<Flashcard> cards)
    {
        _cards = cards;
    }

    public int Count => _cards.Count;

    /// <summary>
    /// Load flashcards from the embedded cards.json resource.
    /// Cards are initially all due (NextReview = now).
    /// </summary>
    public static FlashcardDeck LoadFromEmbeddedJson()
    {
        var assembly = Assembly.GetExecutingAssembly();
        string resourceName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith("cards.json", StringComparison.OrdinalIgnoreCase));

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
        };

        var rawCards = JsonSerializer.Deserialize<List<RawCard>>(stream, options)
            ?? throw new InvalidOperationException("Failed to deserialize cards.json.");

        var cards = rawCards.Select(rc => new Flashcard
        {
            Question   = rc.Question,
            Answer     = rc.Answer,
            NextReview = DateTimeOffset.UtcNow, // all due immediately on first run
            Interval   = 1,
            EaseFactor = 2.5,
        }).ToList();

        return new FlashcardDeck(cards);
    }

    /// <summary>
    /// Get the next due card, prioritizing overdue cards (those most overdue first).
    /// Returns null if no cards are due.
    /// </summary>
    public Flashcard? GetNextDue()
    {
        return _cards
            .Where(c => c.IsDue)
            .OrderBy(c => c.NextReview)   // most overdue first
            .ThenBy(c => c.EaseFactor)    // harder cards first when tied
            .FirstOrDefault();
    }

    // Internal DTO for JSON deserialization
    private sealed class RawCard
    {
        [JsonPropertyName("question")]
        public string Question { get; init; } = string.Empty;
        [JsonPropertyName("answer")]
        public string Answer   { get; init; } = string.Empty;
    }
}
