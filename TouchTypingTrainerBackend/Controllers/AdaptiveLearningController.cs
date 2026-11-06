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
[Route("api/adaptive-learning")]
public class AdaptiveLearningController(IMediator _mediator) : ControllerBase
{
    [HttpGet("character-skills")]
    [ProducesResponseType(typeof(List<UserCharacterSkillResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserCharacterSkillResponse>>> GetCharacterSkills([FromQuery] SkillStatisticsRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var results = await _mediator.Send(new GetUserCharacterSkills(userId, request.LayoutId, request.SourceType));
        return Ok(results.Select(AdaptiveResponseMapper.Map).ToList());
    }

    [HttpGet("combination-skills")]
    [ProducesResponseType(typeof(List<UserCombinationSkillResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserCombinationSkillResponse>>> GetCombinationSkills([FromQuery] SkillStatisticsRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var results = await _mediator.Send(new GetUserCombinationSkills(userId, request.LayoutId, request.SourceType));
        return Ok(results.Select(AdaptiveResponseMapper.Map).ToList());
    }

    [HttpGet("character-confusions")]
    [ProducesResponseType(typeof(List<UserCharacterConfusionResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<UserCharacterConfusionResponse>>> GetCharacterConfusions([FromQuery] SkillStatisticsRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var results = await _mediator.Send(new GetUserCharacterConfusions(userId, request.LayoutId, request.SourceType));
        return Ok(results.Select(AdaptiveResponseMapper.Map).ToList());
    }

    [HttpGet("profile-snapshots")]
    [ProducesResponseType(typeof(List<SkillProfileSnapshotResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<SkillProfileSnapshotResponse>>> GetProfileSnapshots([FromQuery] SkillProfileSnapshotListRequest request)
    {
        var userId = await _mediator.Send(new GetUserId());
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }
        var results = await _mediator.Send(new GetSkillProfileSnapshots(userId, request.LayoutId));
        return Ok(results.Select(AdaptiveResponseMapper.Map).ToList());
    }
}
