using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

[Authorize]
[ApiController]
[TypeFilter(typeof(AdaptiveApiExceptionFilter))]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
[Route("api/adaptive-exercises")]
public class AdaptiveExercisesController(IMediator _mediator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<AdaptiveExerciseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AdaptiveExerciseResponse>>> GetExercises([FromQuery] AdaptiveExerciseListRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var exercises = await _mediator.Send(new GetAdaptiveExercises(userId, request.LayoutId));
        return Ok(exercises.Select(AdaptiveResponseMapper.Map).ToList());
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AdaptiveExerciseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdaptiveExerciseResponse>> GetExercise([FromRoute] AdaptiveExerciseDetailRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var exercise = await _mediator.Send(new GetAdaptiveExerciseById(userId, request.Id));
        return exercise is null ? NotFound() : Ok(AdaptiveResponseMapper.Map(exercise));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CreatedIdResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedIdResponse>> CreateExercise([FromBody] AdaptiveExerciseCreateRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var id = await _mediator.Send(new CreateAdaptiveExercise(userId, request));
        return CreatedAtAction(nameof(GetExercise), new { id }, new CreatedIdResponse { Id = id });
    }

    [HttpGet("results")]
    [ProducesResponseType(typeof(List<AdaptiveExerciseResultResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AdaptiveExerciseResultResponse>>> GetResults([FromQuery] AdaptiveExerciseResultHistoryRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var results = await _mediator.Send(new GetAdaptiveExerciseResults(userId, request.AdaptiveExerciseId));
        return Ok(results.Select(AdaptiveResponseMapper.Map).ToList());
    }

    [HttpPost("results")]
    [ProducesResponseType(typeof(CreatedIdResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedIdResponse>> CreateResult([FromBody] AdaptiveExerciseResultCreateRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var id = await _mediator.Send(new CreateAdaptiveExerciseResult(userId, request));
        if (id is null)
        {
            return NotFound();
        }
        return CreatedAtAction(nameof(GetResults), new { adaptiveExerciseId = request.AdaptiveExerciseId },
            new CreatedIdResponse { Id = id.Value });
    }
}
