namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles inserting or updating course progress for specified user.
/// </summary>
public class UpsertUserCourseProgressHandler(
    IProgressRepository _repo) : IRequestHandler<UpsertUserCourseProgress>
{
    /// <summary>
    /// Handles the request to insert or update the course progress for specified user.
    /// </summary>
    public async Task Handle(UpsertUserCourseProgress request, CancellationToken cancellationToken)
    {
        await _repo.UpsertUserCourseProgressAsync(request.UserId, request.CourseId);
    }
}
