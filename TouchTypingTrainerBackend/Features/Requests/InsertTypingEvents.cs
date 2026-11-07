using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

public record InsertTypingEvents(string UserId, int SessionId, TypingEventsInsertRequest Batch) : IRequest<int>;
