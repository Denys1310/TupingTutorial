namespace TouchTypingTrainerBackend.Features.Requests;

public class UpsertUserCourseProgress : IRequest
{
    public string UserId { get; private set; }
    public int CourseId { get; private set; }

    public UpsertUserCourseProgress(string userId, int courseId)
    {
        UserId = userId;
        CourseId = courseId;
    }
}
