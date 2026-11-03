using System.Security.Claims;

namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the authenticated user's identifier.
/// </summary>
public class GetUserIdHandler(
    IHttpContextAccessor _accessor)
    : IRequestHandler<GetUserId, string?>
{
    /// <summary>
    /// Handles the request to retrieve the authenticated user's identifier.
    /// </summary>
    public Task<string?> Handle(GetUserId request, CancellationToken cancellationToken)
    {
        return Task.FromResult(
            _accessor.HttpContext?
                .User
                .FindFirstValue(ClaimTypes.NameIdentifier));
    }
}
