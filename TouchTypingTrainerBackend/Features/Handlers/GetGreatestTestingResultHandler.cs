using MediatR;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetGreatestTestingResultHandler(
    IUserResultRepository _repo)
    : IRequestHandler<GetGreatestTestingResult, TestingResult>
{
    public async Task<TestingResult> Handle(GetGreatestTestingResult request, CancellationToken cancellationToken)
    {
        var results = await _repo.GetUserTestingResultsAsync(request.UserId);

        var highes = results
            .OrderByDescending(r => r.Speed)
            .FirstOrDefault();

        return highes;
    }
}
