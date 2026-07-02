using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace TouchTypingTrainerBackend.Controllers;

[Authorize]
[Route("api/[controller]")]
[ApiController]
public class UserController(IMediator _mediator) : ControllerBase
{

    [HttpGet("get-email")]
    public async Task<IActionResult> GetUserEmail()
    {
        var email = await _mediator.Send(new GetUserEmail());

        return Ok(email);
    }
}
