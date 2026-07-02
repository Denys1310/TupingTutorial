namespace TouchTypingTrainerBackend.Features.Handlers;

public class UpsertUserCourseProgressHandler(
    IProgressRepository _repo) : IRequestHandler<UpsertUserCourseProgress>
{
    public async Task Handle(UpsertUserCourseProgress request, CancellationToken cancellationToken)
    {
        await _repo.UpsertUserCourseProgressAsync(request.UserId, request.CourseId);
    }
}
