namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve all courses for specified user.
/// </summary>
public class GetUserCourses : IRequest<List<Course>>
{
    public string UserId { get; private set; }
    public GetUserCourses(string userId)
    {
        UserId = userId;
    }
}
