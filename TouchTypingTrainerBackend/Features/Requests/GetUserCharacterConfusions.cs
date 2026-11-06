namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// GetUserCharacterConfusions for the authenticated user supplied by the controller.
/// </summary>
public class GetUserCharacterConfusions : IRequest<List<UserCharacterConfusion>>
{
    public string UserId { get; private set; }
    public int? LayoutId { get; private set; }
    public byte? SourceType { get; private set; }

    public GetUserCharacterConfusions(string userId, int? layoutId, byte? sourceType)
    {
        UserId = userId;
        LayoutId = layoutId;
        SourceType = sourceType;
    }
}
