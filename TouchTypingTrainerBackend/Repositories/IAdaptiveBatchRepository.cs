using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories;

public interface IAdaptiveBatchRepository
{
    Task<AdaptiveExerciseBatch> InsertAsync(string userId, Guid batchId, BatchGenerationRequest request,
        BatchGenerationResponse response, CancellationToken cancellationToken = default);
    Task<AdaptiveExerciseBatch?> GetAsync(string userId, Guid batchId, CancellationToken cancellationToken = default);
}

public interface IAdaptiveGenerationRepository
{
    Task<AdaptiveEligibility> GetEligibilityAsync(string userId, CancellationToken cancellationToken = default);
    /// <summary>Null means nonexistent layout; empty means layout has no keys.</summary>
    Task<IReadOnlyCollection<string>?> GetLayoutCharactersAsync(int layoutId, CancellationToken cancellationToken = default);
}
