using System.Security.Claims;

namespace TouchTypingTrainerBackend.Features.Handlers;

public class GetUserEmailHandler(
    IHttpContextAccessor _accessor)
    : IRequestHandler<GetUserEmail, string>
{
    public async Task<string> Handle(GetUserEmail request, CancellationToken cancellationToken)
    {
        return await Task.FromResult(
            _accessor
                .HttpContext
                .User
                .FindFirstValue(ClaimTypes.Email)
            );
    }
}
