using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class CreateTypingSessionContextHandler(ITypingTelemetryRepository _repo)
    : IRequestHandler<CreateTypingSessionContext, int>
{
    public Task<int> Handle(CreateTypingSessionContext request, CancellationToken cancellationToken)
    {
        Validator.ValidateObject(request.Session, new ValidationContext(request.Session), true);
        return _repo.InsertTypingSessionContextAsync(request.UserId, request.Session);
    }
}
