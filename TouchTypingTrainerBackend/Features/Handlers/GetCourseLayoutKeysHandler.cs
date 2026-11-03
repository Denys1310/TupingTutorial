namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving all layout keys required by the course.
/// </summary>
public class GetCourseLayoutKeysHandler(
    ILayoutRepository _repo)
    : IRequestHandler<GetCourseLayoutKeys, List<LayoutKey>>
{
    /// <summary>
    /// Handles the request to retrieve all layout keys required by the specified course.
    /// </summary>
    public async Task<List<LayoutKey>> Handle(GetCourseLayoutKeys request, CancellationToken cancellationToken)
    {
        return await _repo.GetCourseLayoutKeysAsync(request.CourseId);
    }
}
