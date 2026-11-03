namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles adding a new user testing result.
/// </summary>
public class AddUserTestingResultHandler(
    IUserResultRepository _repo) 
    : IRequestHandler<AddUserTestingResult>
{
    /// <summary>
    /// Handles the request to add a new user testing result.
    /// </summary>
    public async Task Handle(AddUserTestingResult request, CancellationToken cancellationToken)
    {
        await _repo.AddUserTestingResultAsync(request.UserId, request.TestId, request.Result);
    }
}
