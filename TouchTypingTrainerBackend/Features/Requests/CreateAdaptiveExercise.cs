using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// CreateAdaptiveExercise for the authenticated user supplied by the controller.
/// </summary>
public class CreateAdaptiveExercise : IRequest<int>
{
    public string UserId { get; private set; }
    public AdaptiveExerciseCreateRequest Exercise { get; private set; }

    public CreateAdaptiveExercise(string userId, AdaptiveExerciseCreateRequest exercise)
    {
        UserId = userId;
        Exercise = exercise;
    }
}
