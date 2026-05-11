using SystemDesignFlashcards;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("╔══════════════════════════════════════════════════════╗");
Console.WriteLine("║       SYSTEM DESIGN FLASHCARD QUIZ (SM-2)           ║");
Console.WriteLine("║         Spaced Repetition for Deep Retention        ║");
Console.WriteLine("╚══════════════════════════════════════════════════════╝");
Console.WriteLine();

var deck = FlashcardDeck.LoadFromEmbeddedJson();
Console.WriteLine($"Loaded {deck.Count} flashcards.");
Console.WriteLine("Rate each answer 1-5: (1=Blackout, 2=Wrong, 3=Hard, 4=Good, 5=Easy)");
Console.WriteLine("Press Ctrl+C to exit and save progress.");
Console.WriteLine();

int sessionCorrect = 0;
int sessionTotal   = 0;

while (true)
{
    var card = deck.GetNextDue();
    if (card is null)
    {
        Console.WriteLine("All cards are up to date! Come back tomorrow.");
        break;
    }

    sessionTotal++;

    Console.WriteLine($"┌─ Card {sessionTotal} ──────────────────────────────────────────┐");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"  Q: {card.Question}");
    Console.ResetColor();
    Console.WriteLine($"└──────────────────────────────────────────────────┘");
    Console.WriteLine();
    Console.Write("  Press Enter to reveal answer...");
    Console.ReadLine();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  A: {card.Answer}");
    Console.ResetColor();
    Console.WriteLine();

    int rating = 0;
    while (rating < 1 || rating > 5)
    {
        Console.Write("  Rate your recall (1=Blackout, 2=Wrong, 3=Hard, 4=Good, 5=Easy): ");
        string input = Console.ReadLine() ?? "3";
        int.TryParse(input.Trim(), out rating);
        if (rating < 1 || rating > 5)
            Console.WriteLine("  Please enter a number between 1 and 5.");
    }

    if (rating >= 4) sessionCorrect++;

    card.ApplySM2(rating);

    string nextReview = card.NextReview.Date == DateTimeOffset.UtcNow.Date
        ? "today"
        : card.NextReview > DateTimeOffset.UtcNow.AddDays(1)
            ? $"in {card.Interval} day(s)"
            : "tomorrow";

    Console.ForegroundColor = rating >= 4 ? ConsoleColor.Green : ConsoleColor.Yellow;
    Console.WriteLine($"  Next review: {nextReview}  (interval: {card.Interval}d, EF: {card.EaseFactor:F2})");
    Console.ResetColor();
    Console.WriteLine();
}

Console.WriteLine();
Console.WriteLine($"Session Summary: {sessionCorrect}/{sessionTotal} recalled well (rating ≥ 4)");
if (sessionTotal > 0)
{
    double pct = sessionCorrect * 100.0 / sessionTotal;
    Console.WriteLine($"Score: {pct:F0}%  " + (pct >= 80 ? "Excellent!" : pct >= 60 ? "Good progress." : "Keep reviewing!"));
}
