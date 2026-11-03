namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving a course by the specified identifier.
/// </summary>
public class GetCourseByIdHandler(ICourseRepository _repo) : IRequestHandler<GetCourseById, Course>
{
    /// <summary>
    /// Handles the request to retrieve a course by identifier.
    /// </summary>
    public async Task<Course> Handle(GetCourseById request, CancellationToken cancellationToken)
    {
        return await _repo.GetCourseByIdAsync(request.CourseId, request.IncludeLessonsWithExercises);
    }
}
