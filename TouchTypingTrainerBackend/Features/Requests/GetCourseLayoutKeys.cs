namespace TouchTypingTrainerBackend.Features.Requests;

public class GetCourseLayoutKeys : IRequest<List<LayoutKey>>
{
    public int CourseId { get; private set; }
    public GetCourseLayoutKeys(int courseId)
    {
        CourseId = courseId;
    }
}
