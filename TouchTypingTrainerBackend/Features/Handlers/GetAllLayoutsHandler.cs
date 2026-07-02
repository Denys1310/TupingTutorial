namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetAllLayoutsHandler(
    ILayoutRepository _repo)
    : IRequestHandler<GetAllLayouts, List<Layout>>
{
    public async Task<List<Layout>> Handle(GetAllLayouts request, CancellationToken cancellationToken)
    {
        return await _repo.GetAllLayoutsAsync();
    }
}
