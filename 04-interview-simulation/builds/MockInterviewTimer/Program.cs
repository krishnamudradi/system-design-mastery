using MockInterviewTimer;
using System.Text.Json;

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine("╔══════════════════════════════════════════════════════╗");
Console.WriteLine("║        SYSTEM DESIGN MOCK INTERVIEW TIMER           ║");
Console.WriteLine("║            RANCS Framework — 45 Minutes             ║");
Console.WriteLine("╚══════════════════════════════════════════════════════╝");
Console.WriteLine();
Console.WriteLine("This tool walks you through a timed 45-minute interview.");
Console.WriteLine("Press Enter after each prompt. You can add notes at any phase end.");
Console.WriteLine();
Console.Write("Enter the design problem (e.g., 'Design Twitter'): ");
string problem = Console.ReadLine() ?? "Untitled Design Problem";
Console.WriteLine();

var session = new InterviewSession
{
    Date = DateTimeOffset.UtcNow,
    Problem = problem,
    PhaseNotes = new Dictionary<string, string>(),
};

var phases = new[]
{
    ("Clarify",  "Requirements Clarification", 5),
    ("Design",   "High-Level Design",          15),
    ("DeepDive", "Deep Dive",                  15),
    ("QA",       "Q&A / Trade-offs",           10),
};

var totalSw = System.Diagnostics.Stopwatch.StartNew();

foreach (var (key, name, minutes) in phases)
{
    Console.WriteLine($"┌─────────────────────────────────────────────────┐");
    Console.WriteLine($"│  PHASE: {name,-38} │");
    Console.WriteLine($"│  Time:  {minutes} minutes{new string(' ', 39 - minutes.ToString().Length - " minutes".Length)} │");
    Console.WriteLine($"└─────────────────────────────────────────────────┘");

    if (key == "Clarify")
    {
        Console.WriteLine("  Prompts: Who are the users? What's the scale? Read-heavy or write-heavy?");
        Console.WriteLine("           Any specific NFRs (latency, consistency)? Global or regional?");
    }
    else if (key == "Design")
    {
        Console.WriteLine("  Prompts: Draw the HLD. Identify key services and data flows.");
        Console.WriteLine("           Define data model. Walk the read path and write path.");
    }
    else if (key == "DeepDive")
    {
        Console.WriteLine("  Prompts: Pick 1-2 components to design in detail.");
        Console.WriteLine("           Address bottlenecks, failure modes, and trade-offs.");
    }
    else if (key == "QA")
    {
        Console.WriteLine("  Prompts: How would you monitor this? What would you do differently?");
        Console.WriteLine("           What are the hardest scaling challenges?");
    }

    Console.WriteLine();
    Console.Write("  Press Enter to START this phase...");
    Console.ReadLine();

    var phaseStart = DateTimeOffset.UtcNow;
    var phaseSw = System.Diagnostics.Stopwatch.StartNew();
    int totalSeconds = minutes * 60;

    // Countdown: show remaining time every 30 seconds (non-blocking simulation)
    Console.WriteLine($"  Timer started. You have {minutes} minutes.");
    Console.WriteLine($"  Press Enter at any time to add notes and end phase early.");
    Console.WriteLine();

    // Non-blocking timer using Task and Console.ReadLine
    bool phaseEnded = false;
    var timerTask = Task.Run(async () =>
    {
        int elapsed = 0;
        while (elapsed < totalSeconds && !phaseEnded)
        {
            await Task.Delay(30_000); // update every 30s
            elapsed += 30;
            if (!phaseEnded && elapsed < totalSeconds)
            {
                int remaining = totalSeconds - elapsed;
                Console.WriteLine($"\r  [{name}] {remaining / 60}m {remaining % 60:D2}s remaining...   ");
            }
        }
        if (!phaseEnded)
        {
            Console.WriteLine($"\n  TIME UP for {name}!");
            Console.WriteLine("  Press Enter to continue...");
        }
    });

    Console.ReadLine(); // Wait for user input
    phaseEnded = true;
    phaseSw.Stop();

    Console.Write($"  Notes for {name} (press Enter to skip): ");
    string notes = Console.ReadLine() ?? string.Empty;
    session.PhaseNotes[key] = string.IsNullOrWhiteSpace(notes)
        ? $"(no notes — {phaseSw.Elapsed.Minutes}m {phaseSw.Elapsed.Seconds:D2}s elapsed)"
        : $"{notes} [{phaseSw.Elapsed.Minutes}m {phaseSw.Elapsed.Seconds:D2}s]";

    Console.WriteLine();
}

totalSw.Stop();
session.TotalDurationSeconds = (int)totalSw.Elapsed.TotalSeconds;

// Save session to JSON
string fileName = $"interview-session-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json";
string json = JsonSerializer.Serialize(session, new JsonSerializerOptions { WriteIndented = true });
File.WriteAllText(fileName, json);

Console.WriteLine("╔══════════════════════════════════════════════════════╗");
Console.WriteLine("║                  SESSION COMPLETE                   ║");
Console.WriteLine("╚══════════════════════════════════════════════════════╝");
Console.WriteLine($"  Problem:   {session.Problem}");
Console.WriteLine($"  Date:      {session.Date:yyyy-MM-dd HH:mm:ss} UTC");
Console.WriteLine($"  Duration:  {totalSw.Elapsed.Minutes}m {totalSw.Elapsed.Seconds:D2}s");
Console.WriteLine();
Console.WriteLine("  Phase Notes:");
foreach (var (phase, notes) in session.PhaseNotes)
    Console.WriteLine($"    [{phase,8}] {notes}");
Console.WriteLine();
Console.WriteLine($"  Session saved to: {fileName}");
Console.WriteLine();
Console.WriteLine("Self-Assessment: Rate yourself 1-5 on:");
Console.WriteLine("  - Did you clarify before designing?");
Console.WriteLine("  - Did you do napkin math?");
Console.WriteLine("  - Did you articulate trade-offs explicitly?");
Console.WriteLine("  - Did you handle failure scenarios?");
Console.WriteLine("  - Did you drive the conversation?");
