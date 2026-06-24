using MediatR;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetUserTestingResultsHandler(
    IUserResultRepository _repo) 
    : IRequestHandler<GetUserTestingResults, List<TestingResult>>
{
    public async Task<List<TestingResult>> Handle(GetUserTestingResults request, CancellationToken cancellationToken)
    {
        return await _repo.GetUserTestingResultsAsync(request.UserId);
    }
}
