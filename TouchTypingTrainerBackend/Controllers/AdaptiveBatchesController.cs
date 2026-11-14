using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

[Authorize]
[ApiController]
[Route("api/adaptive-batches")]
[TypeFilter(typeof(AdaptiveGenerationExceptionFilter))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
public sealed class AdaptiveBatchesController(IMediator mediator) : ControllerBase
{
    [HttpGet("eligibility")]
    [ProducesResponseType(typeof(AdaptiveEligibility), StatusCodes.Status200OK)]
    public async Task<ActionResult<AdaptiveEligibility>> Eligibility(CancellationToken cancellationToken)
    {
        var userId = await mediator.Send(new GetUserId(), cancellationToken);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        return Ok(await mediator.Send(new GetAdaptiveGenerationEligibility(userId), cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AdaptiveBatchResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<AdaptiveBatchResponse>> Generate([FromBody] AdaptiveGenerationRequest request, CancellationToken cancellationToken)
    {
        var userId = await mediator.Send(new GetUserId(), cancellationToken);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var batch = await mediator.Send(new GenerateAdaptiveBatch(userId, request.LayoutId), cancellationToken);
        return CreatedAtAction(nameof(GetBatch), new { batchId = batch.BatchId }, AdaptiveBatchResponse.From(batch));
    }

    [HttpGet("{batchId:guid}")]
    [ProducesResponseType(typeof(AdaptiveBatchResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AdaptiveBatchResponse>> GetBatch(Guid batchId, CancellationToken cancellationToken)
    {
        var userId = await mediator.Send(new GetUserId(), cancellationToken);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        if (batchId == Guid.Empty) return BadRequest();
        var batch = await mediator.Send(new GetAdaptiveBatch(userId, batchId), cancellationToken);
        return batch is null ? NotFound() : Ok(AdaptiveBatchResponse.From(batch));
    }
}
