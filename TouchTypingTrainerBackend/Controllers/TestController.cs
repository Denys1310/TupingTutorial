using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

/// <summary>
/// Test API controller.
/// </summary>
[Authorize]
[Route("api/[controller]")]
[ApiController]
public class TestController(IMediator _mediator) : ControllerBase
{
    /// <summary>
    /// Gets random testing material set.
    /// </summary>
    /// <param name="layoutId">Related layout identifier.</param>
    [AllowAnonymous]
    [HttpGet("get-random-test-set")]
    public async Task<TestingMaterial> GetRandomTestingMaterial(int layoutId)
    {
        return await _mediator.Send(new GetRandomTestingMaterial(layoutId));
    }

    /// <summary>
    /// Gets user-related testing results.
    /// </summary>
    [HttpGet("get-testing-results")]
    public async Task<List<TestingResult>> GetTestingResults()
    {
        string userId = await _mediator.Send(new GetUserId());
        var results = await _mediator.Send(new GetUserTestingResults(userId));

        return results;
    }

    /// <summary>
    /// Completes typing test.
    /// </summary>
    /// <param name="request">Test complete request.</param>
    [AllowAnonymous]
    [HttpPost("complete")]
    public async Task<TestingResult> CompleteTest([FromBody] TestCompleteRequest request)
    {
        var result = await _mediator.Send(new CalculateUserResult(request.TestingMaterial.Text,
            request.MistakesCount,
            request.Duration));

        var testingResult = new TestingResult()
        {
            Accuracy = result.Accuracy,
            Speed = result.Speed
        };

        string userId = await _mediator.Send(new GetUserId());

        if (userId is not null)
        {
            await _mediator.Send(new AddUserTestingResult(userId,
                request.TestingMaterial.Id, testingResult));
        }

        return testingResult;
    }

    [HttpGet("get-greatest-result")]
    public async Task<TestingResult> GetGreatestTestingResult()
    {
        string userId = await _mediator.Send(new GetUserId());
        return await _mediator.Send(new GetGreatestTestingResult(userId));
    }
}
