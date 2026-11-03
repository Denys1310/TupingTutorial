namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrive all the layout keys required by the course.
/// </summary>
public class GetCourseLayoutKeys : IRequest<List<LayoutKey>>
{
    /// <summary>
    /// Gets the course identifier.
    /// </summary>
    public int CourseId { get; private set; }
    public GetCourseLayoutKeys(int courseId)
    {
        CourseId = courseId;
    }
}
