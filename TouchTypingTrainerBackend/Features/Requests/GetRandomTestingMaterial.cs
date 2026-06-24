using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class GetRandomTestingMaterial : IRequest<TestingMaterial>
{
    public int LayoutId { get; private set; }

    public GetRandomTestingMaterial(int layoutId)
    {
        LayoutId = layoutId;
    }
}
