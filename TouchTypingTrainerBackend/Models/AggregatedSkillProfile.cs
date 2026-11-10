namespace TouchTypingTrainerBackend.Models;

public record AggregatedCharacterSkill(string Character, int TotalAttempts, int ErrorCount, int ContributingSessionCount)
{
    public double ErrorRate => (double)ErrorCount / TotalAttempts;
}

public record AggregatedCombinationSkill(string Bigram, int TotalOccurrences, int ErrorOccurrences, int ContributingSessionCount)
{
    public double ErrorRate => (double)ErrorOccurrences / TotalOccurrences;
}

public record AggregatedCharacterConfusion(string ExpectedCharacter, string ActualCharacter, int Count, int ContributingSessionCount);

/// <summary>ResultType retains UserResult values: 0 exercise, 1 test; not database skill SourceType.</summary>
public record SourceSkillProfile(byte ResultType, int ContributingSessionCount,
    IReadOnlyList<AggregatedCharacterSkill> Characters,
    IReadOnlyList<AggregatedCombinationSkill> Combinations,
    IReadOnlyList<AggregatedCharacterConfusion> Confusions);

/// <summary>One layout only. Empty input has null LayoutId and no sources.</summary>
public record AggregatedSkillProfile(int? LayoutId, int ContributingSessionCount, IReadOnlyList<SourceSkillProfile> Sources);
