namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetAdaptiveExerciseResults for the authenticated user supplied by the controller.
/// </summary>
public class GetAdaptiveExerciseResults : IRequest<List<AdaptiveExerciseResult>>
{
    public string UserId { get; private set; }
    public int? AdaptiveExerciseId { get; private set; }

    public GetAdaptiveExerciseResults(string userId, int? adaptiveExerciseId)
    {
        UserId = userId;
        AdaptiveExerciseId = adaptiveExerciseId;
    }
}
