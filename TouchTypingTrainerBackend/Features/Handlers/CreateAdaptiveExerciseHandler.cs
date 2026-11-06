namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles CreateAdaptiveExercise using user-scoped repository operations.
/// </summary>
public class CreateAdaptiveExerciseHandler(IAdaptiveExerciseRepository _repo)
    : IRequestHandler<CreateAdaptiveExercise, int>
{
    public async Task<int> Handle(CreateAdaptiveExercise request, CancellationToken cancellationToken)
    {
        var input = request.Exercise;
        var exercise = new AdaptiveExercise
        {
            UserId = request.UserId,
            LayoutId = input.LayoutId,
            StudySet = input.StudySet,
            Strategy = input.Strategy,
            StrategyVersion = input.StrategyVersion,
            TargetCharacters = input.TargetCharacters.GetRawText(),
            TargetCombinations = input.TargetCombinations.GetRawText(),
            GenerationParameters = input.GenerationParameters.GetRawText()
        };

        return await _repo.InsertAdaptiveExerciseAsync(request.UserId, exercise);
    }
}
