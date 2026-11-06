namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetSkillProfileSnapshots for the authenticated user supplied by the controller.
/// </summary>
public class GetSkillProfileSnapshots : IRequest<List<SkillProfileSnapshot>>
{
    public string UserId { get; private set; }
    public int? LayoutId { get; private set; }

    public GetSkillProfileSnapshots(string userId, int? layoutId)
    {
        UserId = userId;
        LayoutId = layoutId;
    }
}
