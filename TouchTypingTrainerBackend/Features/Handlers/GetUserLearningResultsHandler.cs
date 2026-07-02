namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetUserLearningResultsHandler(
    IUserResultRepository _repo)
    : IRequestHandler<GetUserLearningResults, List<LearningResult>>
{
    public async Task<List<LearningResult>> Handle(GetUserLearningResults request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserLearningResultsAsync(request.UserId, request.CourseId);
    }
}
