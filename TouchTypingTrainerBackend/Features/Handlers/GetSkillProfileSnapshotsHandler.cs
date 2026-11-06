namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles GetSkillProfileSnapshots using user-scoped repository operations.
/// </summary>
public class GetSkillProfileSnapshotsHandler(ISkillStatisticsRepository _repo)
    : IRequestHandler<GetSkillProfileSnapshots, List<SkillProfileSnapshot>>
{
    public async Task<List<SkillProfileSnapshot>> Handle(GetSkillProfileSnapshots request, CancellationToken cancellationToken)
    {
        return await _repo.GetSkillProfileSnapshotsAsync(request.UserId, request.LayoutId);
    }
}
