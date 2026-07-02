namespace TouchTypingTrainerBackend.Features.Handlers;

public class AddUserLearningResultHandler(
    IUserResultRepository _repo)
    : IRequestHandler<AddUserLearningResult>
{
    public async Task Handle(AddUserLearningResult request, CancellationToken cancellationToken)
    {
        await _repo.AddUserLearningResultAsync(request.UserId, request.LearningResult);
    }
}
