using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AdaptiveGenerationRequest
{
    [Range(1, int.MaxValue)]
    public int LayoutId { get; set; }
}

public record AdaptiveEligibility(int CompletedLessons, int CompletedTests)
{
    public bool IsEligible => CompletedLessons >= 9 || CompletedTests >= 3;
}

public record PersistedBatchExercise(int Order, AdaptationExerciseType Type, AdaptiveExercise Exercise);
public record AdaptiveExerciseBatch(Guid BatchId, int LayoutId, IReadOnlyList<PersistedBatchExercise> Exercises);
public record AdaptiveBatchExerciseResponse(int Order, AdaptationExerciseType Type, AdaptiveExerciseResponse Exercise);
public record AdaptiveBatchResponse(Guid BatchId, int LayoutId, IReadOnlyList<AdaptiveBatchExerciseResponse> Exercises)
{
    public static AdaptiveBatchResponse From(AdaptiveExerciseBatch batch) => new(batch.BatchId, batch.LayoutId,
        batch.Exercises.Select(e => new AdaptiveBatchExerciseResponse(e.Order, e.Type, AdaptiveResponseMapper.Map(e.Exercise))).ToArray());
}

public enum AdaptiveGenerationFailure
{
    InvalidLayout, MissingLayoutPolicy, Ineligible, InsufficientEvidence, NoProblematicTargets,
    InvalidProfile, InvalidGeneratedBatch, DuplicateBatch, Persistence
}

public sealed class AdaptiveGenerationException(AdaptiveGenerationFailure failure) : Exception("Adaptive generation could not be completed.")
{
    public AdaptiveGenerationFailure Failure { get; } = failure;
}
