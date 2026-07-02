namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetCourseLayoutKeysHandler(
    ILayoutRepository _repo)
    : IRequestHandler<GetCourseLayoutKeys, List<LayoutKey>>
{
    public async Task<List<LayoutKey>> Handle(GetCourseLayoutKeys request, CancellationToken cancellationToken)
    {
        return await _repo.GetCourseLayoutKeysAsync(request.CourseId);
    }
}
