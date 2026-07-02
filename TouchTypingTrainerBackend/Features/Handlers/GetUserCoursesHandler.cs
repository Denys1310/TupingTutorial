namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetUserCoursesHandler(
    IProgressRepository _repo)
    : IRequestHandler<GetUserCourses, List<Course>>
{
    public async Task<List<Course>> Handle(GetUserCourses request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserCoursesAsync(request.UserId);
    }
}
