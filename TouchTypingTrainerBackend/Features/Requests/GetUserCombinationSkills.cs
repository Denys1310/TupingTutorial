namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetUserCombinationSkills for the authenticated user supplied by the controller.
/// </summary>
public class GetUserCombinationSkills : IRequest<List<UserCombinationSkill>>
{
    public string UserId { get; private set; }
    public int? LayoutId { get; private set; }
    public byte? SourceType { get; private set; }

    public GetUserCombinationSkills(string userId, int? layoutId, byte? sourceType)
    {
        UserId = userId;
        LayoutId = layoutId;
        SourceType = sourceType;
    }
}
