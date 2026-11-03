namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles getting all keyboard layouts.
/// </summary>
public class GetAllLayoutsHandler(
    ILayoutRepository _repo)
    : IRequestHandler<GetAllLayouts, List<Layout>>
{
    /// <summary>
    /// Handles the request to retrieve all keyboard layouts.
    /// </summary>
    public async Task<List<Layout>> Handle(GetAllLayouts request, CancellationToken cancellationToken)
    {
        return await _repo.GetAllLayoutsAsync();
    }
}
