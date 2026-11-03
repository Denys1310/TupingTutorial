namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve all keyboard layouts.
/// </summary>
public class GetAllLayouts : IRequest<List<Layout>>
{
    public GetAllLayouts()
    {
    }
}
