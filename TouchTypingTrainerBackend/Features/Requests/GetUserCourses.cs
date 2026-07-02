namespace TouchTypingTrainerBackend.Features.Requests;

public class GetUserCourses : IRequest<List<Course>>
{
    public string UserId { get; private set; }
    public GetUserCourses(string userId)
    {
        UserId = userId;
    }
}
