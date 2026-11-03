namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve all courses.
/// </summary>
public class GetCourses : IRequest<List<Course>>
{
    public GetCourses()
    {
    }
}
