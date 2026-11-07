namespace TouchTypingTrainerBackend.Features.Requests;

public record GetTypingEventsBySessionId(string UserId, int SessionId) : IRequest<List<TypingEvent>>;
