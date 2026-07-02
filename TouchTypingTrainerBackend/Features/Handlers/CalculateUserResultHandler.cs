using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class CalculateUserResultHandler(
    ICalcService _service) 
    : IRequestHandler<CalculateUserResult, UserResult>
{
    public async Task<UserResult> Handle(CalculateUserResult request, CancellationToken cancellationToken)
    {
        return await Task.FromResult(
            _service
                .CalculatePerformance(request.Resourse,
                       request.MistakesCount,
                       request.Duration));
    }
}
