namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the courses for the specified user.
/// </summary>
public class GetUserCoursesHandler(
    IProgressRepository _repo)
    : IRequestHandler<GetUserCourses, List<Course>>
{
    /// <summary>
    /// Handles the request to retrieve the courses for the specified user.
    /// </summary>
    public async Task<List<Course>> Handle(GetUserCourses request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserCoursesAsync(request.UserId);
    }
}
