namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the greatest user's testing result.
/// </summary>
public class GetGreatestTestingResultHandler(
    IUserResultRepository _repo)
    : IRequestHandler<GetGreatestTestingResult, TestingResult>
{
    /// <summary>
    /// Handles the request to retrieve the greatest user's testing result.
    /// </summary>
    public async Task<TestingResult> Handle(GetGreatestTestingResult request, CancellationToken cancellationToken)
    {
        var results = await _repo.GetUserTestingResultsAsync(request.UserId);

        var highes = results
            .OrderByDescending(r => r.Speed)
            .FirstOrDefault();

        return highes;
    }
}
