namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to insert or update course progress for specified user.
/// </summary>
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
