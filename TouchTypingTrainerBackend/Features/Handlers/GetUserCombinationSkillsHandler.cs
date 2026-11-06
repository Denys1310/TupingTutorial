namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetUserCombinationSkills using user-scoped repository operations.
/// </summary>
public class GetUserCombinationSkillsHandler(ISkillStatisticsRepository _repo)
    : IRequestHandler<GetUserCombinationSkills, List<UserCombinationSkill>>
{
    public async Task<List<UserCombinationSkill>> Handle(GetUserCombinationSkills request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserCombinationSkillsAsync(request.UserId, request.LayoutId, request.SourceType);
    }
}
