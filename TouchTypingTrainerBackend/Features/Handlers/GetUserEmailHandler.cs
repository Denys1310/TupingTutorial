using System.Security.Claims;

namespace TouchTypingTrainerBackend.Features.Handlers;

/// <summary>
/// Handles retrieving the authenticated user's email address.
/// </summary>
public class GetUserEmailHandler(
    IHttpContextAccessor _accessor)
    : IRequestHandler<GetUserEmail, string>
{
    /// <summary>
    /// Handles the request to retrieve the authenticated user's email address.
    /// </summary>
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
