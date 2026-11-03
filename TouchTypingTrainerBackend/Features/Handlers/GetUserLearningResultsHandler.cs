namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the learning results for the specified user.
/// </summary>
public class GetUserLearningResultsHandler(
    IUserResultRepository _repo)
    : IRequestHandler<GetUserLearningResults, List<LearningResult>>
{
    /// <summary>
    /// Handles the request to retrieve the learning results for the specified user.
    /// </summary>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<List<LearningResult>> Handle(GetUserLearningResults request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserLearningResultsAsync(request.UserId, request.CourseId);
    }
}
