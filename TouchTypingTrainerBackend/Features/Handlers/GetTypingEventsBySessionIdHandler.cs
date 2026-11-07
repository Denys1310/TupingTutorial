namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetTypingEventsBySessionIdHandler(ITypingTelemetryRepository _repo)
    : IRequestHandler<GetTypingEventsBySessionId, List<TypingEvent>>
{
    public Task<List<TypingEvent>> Handle(GetTypingEventsBySessionId request, CancellationToken cancellationToken) =>
        _repo.GetTypingEventsBySessionIdAsync(request.UserId, request.SessionId);
}
