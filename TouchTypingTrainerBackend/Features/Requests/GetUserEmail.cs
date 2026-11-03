namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve authenticated user's email address.
/// </summary>
public class GetUserEmail : IRequest<string>
{
    public GetUserEmail()
    {
    }
}
