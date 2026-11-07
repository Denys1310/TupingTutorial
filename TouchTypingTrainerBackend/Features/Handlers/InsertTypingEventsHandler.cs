using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class InsertTypingEventsHandler(ITypingTelemetryRepository _repo) : IRequestHandler<InsertTypingEvents, int>
{
    public Task<int> Handle(InsertTypingEvents request, CancellationToken cancellationToken)
    {
        Validator.ValidateObject(request.Batch, new ValidationContext(request.Batch), true);
        var route = new Models.TypingSessionDetailRequest { SessionId = request.SessionId };
        Validator.ValidateObject(route, new ValidationContext(route), true);
        return _repo.InsertTypingEventsAsync(request.UserId, request.SessionId, request.Batch.Events);
    }
}
