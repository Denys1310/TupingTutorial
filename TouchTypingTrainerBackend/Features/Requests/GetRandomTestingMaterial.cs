namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve a random test set.
/// </summary>
public class GetRandomTestingMaterial : IRequest<TestingMaterial>
{
    public int LayoutId { get; private set; }

    public GetRandomTestingMaterial(int layoutId)
    {
        LayoutId = layoutId;
    }
}
