using MediatR;
using TouchTypingTrainerBackend.Features.Requests;
using TouchTypingTrainerBackend.Repositories;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class AddUserTestingResultHandler(
    IUserResultRepository _repo) 
    : IRequestHandler<AddUserTestingResult>
{
    public async Task Handle(AddUserTestingResult request, CancellationToken cancellationToken)
    {
        await _repo.AddUserTestingResultAsync(request.UserId, request.TestId, request.Result);
    }
}
