using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class GetGreatestTestingResult : IRequest<TestingResult>
{
    public string UserId { get; set; }

    public GetGreatestTestingResult(string userId)
    {
        UserId = userId;
    }
}
