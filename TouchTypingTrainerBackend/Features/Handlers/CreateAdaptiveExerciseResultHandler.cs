namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles CreateAdaptiveExerciseResult using user-scoped repository operations.
/// </summary>
public class CreateAdaptiveExerciseResultHandler(IAdaptiveExerciseResultRepository _repo, IAdaptiveExerciseRepository _exercises)
    : IRequestHandler<CreateAdaptiveExerciseResult, int?>
{
    public async Task<int?> Handle(CreateAdaptiveExerciseResult request, CancellationToken cancellationToken)
    {
        var input = request.Result;
        var exercise = await _exercises.GetAdaptiveExerciseByIdAsync(request.UserId, input.AdaptiveExerciseId);
        if (exercise is null)
        {
            return null;
        }

        var result = new AdaptiveExerciseResult
        {
            UserId = request.UserId,
            AdaptiveExerciseId = input.AdaptiveExerciseId,
            Accuracy = input.Accuracy,
            Speed = input.Speed,
            StartedAt = input.StartedAt,
            CompletedAt = input.CompletedAt
        };

        return await _repo.InsertAdaptiveExerciseResultAsync(request.UserId, result);
    }
}
