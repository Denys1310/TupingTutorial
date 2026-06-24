using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class GetUserTestingResults : IRequest<List<TestingResult>>
{
    public string UserId { get; private set; }

    public GetUserTestingResults(string userId)
    {
        UserId = userId;
    }
}
