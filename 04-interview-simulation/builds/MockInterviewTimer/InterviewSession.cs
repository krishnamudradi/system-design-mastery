namespace MockInterviewTimer;

using System.Text.Json.Serialization;

/// <summary>
/// Represents a single mock interview session with per-phase notes and timing.
/// Serialized to JSON at session end for review and tracking progress over time.
/// </summary>
public sealed class InterviewSession
{
    /// <summary>UTC timestamp when the session started.</summary>
    public DateTimeOffset Date { get; init; }

    /// <summary>The design problem attempted (e.g., "Design Twitter").</summary>
    public string Problem { get; init; } = string.Empty;

    /// <summary>
    /// Notes captured at the end of each phase.
    /// Key: phase name (Clarify, Design, DeepDive, QA).
    /// Value: user notes + elapsed time.
    /// </summary>
    public Dictionary<string, string> PhaseNotes { get; init; } = new();

    /// <summary>Total wall-clock duration of the session in seconds.</summary>
    public int TotalDurationSeconds { get; set; }

    /// <summary>Computed property: total duration as a formatted string.</summary>
    [JsonIgnore]
    public string FormattedDuration =>
        $"{TotalDurationSeconds / 60}m {TotalDurationSeconds % 60:D2}s";
}
