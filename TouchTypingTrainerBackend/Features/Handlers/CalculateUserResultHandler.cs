using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;

namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles calculating a user result.
/// </summary>
public class CalculateUserResultHandler(
    ICalcService _service)
    : IRequestHandler<CalculateUserResult, UserResult>
{
    /// <summary>
    /// Handles the request to calculate a user result.
    /// </summary>
    public async Task<UserResult> Handle(CalculateUserResult request, CancellationToken cancellationToken)
    {
        return await Task.FromResult(
            _service
                .CalculatePerformance(request.Resourse,
                       request.MistakesCount,
                       request.Duration));
    }
}
