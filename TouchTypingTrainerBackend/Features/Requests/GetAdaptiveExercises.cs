namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetAdaptiveExercises for the authenticated user supplied by the controller.
/// </summary>
public class GetAdaptiveExercises : IRequest<List<AdaptiveExercise>>
{
    public string UserId { get; private set; }
    public int? LayoutId { get; private set; }

    public GetAdaptiveExercises(string userId, int? layoutId)
    {
        UserId = userId;
        LayoutId = layoutId;
    }
}
