namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve authenticated user's identifier.
/// </summary>
public class GetUserId : IRequest<string?>
{
    public GetUserId()
    {
    }
}
