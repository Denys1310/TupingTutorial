namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve all user's testing results.
/// </summary>
public class GetUserTestingResults : IRequest<List<TestingResult>>
{
    public string UserId { get; private set; }

    public GetUserTestingResults(string userId)
    {
        UserId = userId;
    }
}
