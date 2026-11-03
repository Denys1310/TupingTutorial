namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve the greatest user's testing result.
/// </summary>
public class GetGreatestTestingResult : IRequest<TestingResult>
{
    public string UserId { get; set; }

    public GetGreatestTestingResult(string userId)
    {
        UserId = userId;
    }
}
