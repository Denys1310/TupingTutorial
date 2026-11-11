namespace TouchTypingTrainerBackend.Models;

/// <summary>Caller-supplied policy; the engine validates this input on every call.</summary>
public record AdaptationInput(AggregatedSkillProfile Profile, int LayoutId, string Language,
    IReadOnlyCollection<string> SupportedCharacters);

public record AdaptationOptions
{
    public double RegularWeight { get; init; } = 1.0;
    public double TestingWeight { get; init; } = 1.5;
    public int MinimumObservations { get; init; } = 10;
    public int MaximumCharacters { get; init; } = 3;
    public int MaximumBigrams { get; init; } = 2;
}

public enum AdaptationStatus { PlanCreated, InsufficientObservations, NoProblematicTargets }
public enum AdaptationExerciseType { IsolatedCharacters, Combinations, Words, PracticalText }

public record AdaptationSourceEvidence(byte ResultType, int Observations, int Errors,
    int ContributingSessionCount, double Weight);
public record AdaptationTarget(string Key, double Score, long Observations, long Errors,
    IReadOnlyList<AdaptationSourceEvidence> Sources);
/// <summary>Generation stage only. Empty target categories remain explicit in the plan.</summary>
public record AdaptationExerciseSpecification(int Order, AdaptationExerciseType Type);
public record AdaptationPlan(int LayoutId, string Language, string StrategyVersion,
    IReadOnlyList<AdaptationTarget> Characters, IReadOnlyList<AdaptationTarget> Bigrams,
    IReadOnlyList<AdaptationExerciseSpecification> Exercises);
public record AdaptationDecision(AdaptationStatus Status, AdaptationPlan? Plan);
