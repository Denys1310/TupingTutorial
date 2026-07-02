namespace TouchTypingTrainerBackend.Features.Requests;

public class GetCurrentExercise : IRequest<Exercise>
{
    public string UserId { get; private set; }
    public int CourseId { get; private set; }
    public int? ExerciseId { get; private set; }

    public GetCurrentExercise(string userId, int courseId, int? exerciseId)
    {
        UserId = userId;
        CourseId = courseId;
        ExerciseId = exerciseId;
    }
}
