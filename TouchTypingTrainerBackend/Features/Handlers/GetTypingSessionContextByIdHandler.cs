namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetTypingSessionContextByIdHandler(ITypingTelemetryRepository _repo)
    : IRequestHandler<GetTypingSessionContextById, TypingSessionContext?>
{
    public Task<TypingSessionContext?> Handle(GetTypingSessionContextById request, CancellationToken cancellationToken) =>
        _repo.GetTypingSessionContextByIdAsync(request.UserId, request.SessionId);
}
