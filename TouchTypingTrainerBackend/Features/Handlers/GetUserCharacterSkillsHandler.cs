namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetUserCharacterSkills using user-scoped repository operations.
/// </summary>
public class GetUserCharacterSkillsHandler(ISkillStatisticsRepository _repo)
    : IRequestHandler<GetUserCharacterSkills, List<UserCharacterSkill>>
{
    public async Task<List<UserCharacterSkill>> Handle(GetUserCharacterSkills request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserCharacterSkillsAsync(request.UserId, request.LayoutId, request.SourceType);
    }
}
