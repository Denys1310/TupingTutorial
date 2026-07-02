namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetCurrentExerciseHandler(
    IProgressRepository _repo)
    : IRequestHandler<GetCurrentExercise, Exercise>
{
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
