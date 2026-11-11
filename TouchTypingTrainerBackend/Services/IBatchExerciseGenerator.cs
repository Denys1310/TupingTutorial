using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IBatchExerciseGenerator
{
    /// <summary>Generates and validates one complete batch. No repair, fallback or persistence.</summary>
    Task<BatchGenerationResponse> GenerateAsync(BatchGenerationRequest request, CancellationToken cancellationToken = default);
}
