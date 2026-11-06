namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetUserCharacterSkills for the authenticated user supplied by the controller.
/// </summary>
public class GetUserCharacterSkills : IRequest<List<UserCharacterSkill>>
{
    public string UserId { get; private set; }
    public int? LayoutId { get; private set; }
    public byte? SourceType { get; private set; }

    public GetUserCharacterSkills(string userId, int? layoutId, byte? sourceType)
    {
        UserId = userId;
        LayoutId = layoutId;
        SourceType = sourceType;
    }
}
