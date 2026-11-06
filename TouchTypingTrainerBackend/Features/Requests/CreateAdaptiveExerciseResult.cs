using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// CreateAdaptiveExerciseResult for the authenticated user supplied by the controller.
/// </summary>
public class CreateAdaptiveExerciseResult : IRequest<int?>
{
    public string UserId { get; private set; }
    public AdaptiveExerciseResultCreateRequest Result { get; private set; }

    public CreateAdaptiveExerciseResult(string userId, AdaptiveExerciseResultCreateRequest result)
    {
        UserId = userId;
        Result = result;
    }
}
