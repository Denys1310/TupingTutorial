using System.Security.Claims;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetUserIdHandler(
    IHttpContextAccessor _accessor)
    : IRequestHandler<GetUserId, string?>
{
    public Task<string?> Handle(GetUserId request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            _accessor.HttpContext?
                .User
                .FindFirstValue(ClaimTypes.NameIdentifier));
    }
}
