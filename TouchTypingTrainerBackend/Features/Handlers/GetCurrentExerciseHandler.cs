namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the user's current exercise.
/// </summary>
public class GetCurrentExerciseHandler(
    IProgressRepository _repo)
    : IRequestHandler<GetCurrentExercise, Exercise>
{
    /// <summary>
    /// Handles the request to retrieve user's current exercise.
    /// </summary>
    public async Task<Exercise> Handle(GetCurrentExercise request, CancellationToken cancellationToken)
    {
        var result = new Exercise();

        if (request.ExerciseId is not null)
        {
            result = await _repo.ChooseExerciseAsync(request.UserId,
                request.CourseId,
                request.ExerciseId.Value);
        }
        else
        {
            result = await _repo.GetCurrentExerciseAsync(request.UserId, request.CourseId);
        }

        return result;
    }
}
