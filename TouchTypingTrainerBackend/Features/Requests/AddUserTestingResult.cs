using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class AddUserTestingResult : IRequest
{
    public string UserId { get; private set; }
    public int TestId { get; private set; }
    public TestingResult Result { get; private set; }

    public AddUserTestingResult(string userId, int testId, TestingResult result)
    {
        UserId = userId;
        TestId = testId;
        Result = result;
    }
}
