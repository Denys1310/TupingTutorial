namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetAdaptiveExercises using user-scoped repository operations.
/// </summary>
public class GetAdaptiveExercisesHandler(IAdaptiveExerciseRepository _repo)
    : IRequestHandler<GetAdaptiveExercises, List<AdaptiveExercise>>
{
    public async Task<List<AdaptiveExercise>> Handle(GetAdaptiveExercises request, CancellationToken cancellationToken)
    {
        return await _repo.GetAdaptiveExercisesAsync(request.UserId, request.LayoutId);
    }
}
