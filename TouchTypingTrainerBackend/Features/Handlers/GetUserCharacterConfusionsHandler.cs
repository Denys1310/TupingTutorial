namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetUserCharacterConfusions using user-scoped repository operations.
/// </summary>
public class GetUserCharacterConfusionsHandler(ISkillStatisticsRepository _repo)
    : IRequestHandler<GetUserCharacterConfusions, List<UserCharacterConfusion>>
{
    public async Task<List<UserCharacterConfusion>> Handle(GetUserCharacterConfusions request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserCharacterConfusionsAsync(request.UserId, request.LayoutId, request.SourceType);
    }
}
