namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the specified user's testing results.
/// </summary>
public class GetUserTestingResultsHandler(
    IUserResultRepository _repo) 
    : IRequestHandler<GetUserTestingResults, List<TestingResult>>
{
    /// <summary>
    /// Handles the request to retrieve the specified user's testing results.
    /// </summary>
    public async Task<List<TestingResult>> Handle(GetUserTestingResults request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserTestingResultsAsync(request.UserId);
    }
}
