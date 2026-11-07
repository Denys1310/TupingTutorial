using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

public record CreateTypingSessionContext(string UserId, TypingSessionContextCreateRequest Session) : IRequest<int>;
