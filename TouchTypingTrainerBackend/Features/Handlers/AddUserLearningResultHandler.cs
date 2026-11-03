namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles adding a new user learning result.
/// </summary>
public class AddUserLearningResultHandler(
    IUserResultRepository _repo)
    : IRequestHandler<AddUserLearningResult>
{
    /// <summary>
    /// Handles the request to add a new user learning result.
    /// </summary>
    public async Task Handle(AddUserLearningResult request, CancellationToken cancellationToken)
    {
        await _repo.AddUserLearningResultAsync(request.UserId, request.LearningResult);
    }
}
