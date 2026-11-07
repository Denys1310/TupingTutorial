namespace TouchTypingTrainerBackend.Features.Requests;

public record GetTypingSessionContextById(string UserId, int SessionId) : IRequest<TypingSessionContext?>;
