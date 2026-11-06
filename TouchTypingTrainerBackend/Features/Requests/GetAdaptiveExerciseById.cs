namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetAdaptiveExerciseById for the authenticated user supplied by the controller.
/// </summary>
public class GetAdaptiveExerciseById : IRequest<AdaptiveExercise?>
{
    public string UserId { get; private set; }
    public int Id { get; private set; }

    public GetAdaptiveExerciseById(string userId, int id)
    {
        UserId = userId;
        Id = id;
    }
}
