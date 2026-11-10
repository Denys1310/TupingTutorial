namespace TouchTypingTrainerBackend.Models;

public record CharacterErrorStatistics(string Character, int TotalAttempts, int ErrorCount)
{
    public double ErrorRate => TotalAttempts == 0 ? 0 : (double)ErrorCount / TotalAttempts;
}

public record CharacterConfusionStatistics(string ExpectedCharacter, string ActualCharacter, int Count);

public record BigramErrorStatistics(string Bigram, int TotalOccurrences, int ErrorOccurrences)
{
    public double ErrorRate => TotalOccurrences == 0 ? 0 : (double)ErrorOccurrences / TotalOccurrences;
}

public record TelemetryAnalysisIssue(string Code, int? SequenceNumber = null);

/// <summary>Per-session output retains layout and original ResultType (0 exercise, 1 test).
/// Invalid sessions have diagnostics and no statistics; none of their events contribute.</summary>
public record SessionErrorAnalysis(int? SessionId, int? LayoutId, byte ResultType,
    IReadOnlyList<TelemetryAnalysisIssue> Issues,
    IReadOnlyList<CharacterErrorStatistics> Characters,
    IReadOnlyList<CharacterConfusionStatistics> Confusions,
    IReadOnlyList<BigramErrorStatistics> Bigrams)
{
    public bool IsValid => Issues.Count == 0;
}

public record ErrorAnalysisResult(IReadOnlyList<SessionErrorAnalysis> Sessions);
