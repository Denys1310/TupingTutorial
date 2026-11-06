namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetAdaptiveExerciseResults using user-scoped repository operations.
/// </summary>
public class GetAdaptiveExerciseResultsHandler(IAdaptiveExerciseResultRepository _repo)
    : IRequestHandler<GetAdaptiveExerciseResults, List<AdaptiveExerciseResult>>
{
    public async Task<List<AdaptiveExerciseResult>> Handle(GetAdaptiveExerciseResults request, CancellationToken cancellationToken)
    {
        return await _repo.GetAdaptiveExerciseResultsAsync(request.UserId, request.AdaptiveExerciseId);
    }
}
