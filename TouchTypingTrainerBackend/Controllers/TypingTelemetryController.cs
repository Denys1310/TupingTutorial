using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

[Authorize]
[ApiController]
[TypeFilter(typeof(TypingTelemetryExceptionFilter))]
[Route("api/typing-telemetry/sessions")]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class TypingTelemetryController(IMediator _mediator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CreatedIdResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedIdResponse>> CreateSession([FromBody] TypingSessionContextCreateRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var id = await _mediator.Send(new CreateTypingSessionContext(userId, request));
        return CreatedAtAction(nameof(GetSession), new { sessionId = id }, new CreatedIdResponse { Id = id });
    }

    [HttpPost("{sessionId:int}/events")]
    [ProducesResponseType(typeof(TypingEventsInsertedResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TypingEventsInsertedResponse>> InsertEvents(
        [FromRoute] TypingSessionDetailRequest route, [FromBody] TypingEventsInsertRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var count = await _mediator.Send(new InsertTypingEvents(userId, route.SessionId, request));
        return Ok(new TypingEventsInsertedResponse { InsertedCount = count });
    }

    [HttpGet("{sessionId:int}")]
    [ProducesResponseType(typeof(TypingSessionContext), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TypingSessionContext>> GetSession([FromRoute] TypingSessionDetailRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var session = await _mediator.Send(new GetTypingSessionContextById(userId, request.SessionId));
        return session is null ? NotFound() : Ok(session);
    }

    [HttpGet("{sessionId:int}/events")]
    [ProducesResponseType(typeof(List<TypingEvent>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TypingEvent>>> GetEvents([FromRoute] TypingSessionDetailRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        return Ok(await _mediator.Send(new GetTypingEventsBySessionId(userId, request.SessionId)));
    }
}
