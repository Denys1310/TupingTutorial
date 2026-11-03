namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving all learning courses.
/// </summary>
public class GetCoursesHandler(
    ICourseRepository _repo) 
    : IRequestHandler<GetCourses, List<Course>>
{
    /// <summary>
    /// Handles the request to retrieve all learning courses.
    /// </summary>
    public async Task<List<Course>> Handle(GetCourses request, CancellationToken cancellationToken)
    {
        return await _repo.GetCoursesAsync();
    }
}
