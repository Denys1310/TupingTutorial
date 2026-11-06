namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetAdaptiveExerciseById using user-scoped repository operations.
/// </summary>
public class GetAdaptiveExerciseByIdHandler(IAdaptiveExerciseRepository _repo)
    : IRequestHandler<GetAdaptiveExerciseById, AdaptiveExercise?>
{
    public async Task<AdaptiveExercise?> Handle(GetAdaptiveExerciseById request, CancellationToken cancellationToken)
    {
        return await _repo.GetAdaptiveExerciseByIdAsync(request.UserId, request.Id);
    }
}
