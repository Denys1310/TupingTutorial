using MediatR;
using MediatR.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Entities;
using TouchTypingTrainerBackend.Features;
using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;

namespace TouchTypingTrainerBackend.Controllers
{
    /// <summary>
    /// Test API controller.
    /// </summary>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class TestController : ControllerBase
    {
        /// <summary>
        /// Test service.
        /// </summary>
        //readonly private ITestService _testService;
        readonly IMediator _mediator;

        /// <summary>
        /// User performance calculation service.
        /// </summary>
        readonly private ICalcService _calcService;

        /// <summary>
        /// HttpContext user service.
        /// </summary>
        readonly private IUserService _userService;

        /// <summary>
        /// DI constructor.
        /// </summary>
        public TestController(IMediator mediator,
            ICalcService calcService,
            IUserService userService)
        {
            _mediator = mediator;
            _calcService = calcService;
            _userService = userService;
        }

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
            string userId = _userService.GetUserId();
            var results = await _mediator.Send(new GetUserTestingResults(userId));

            return results;
        }

        /// <summary>
        /// Completes typing test.
        /// </summary>
        /// <param name="request">Test complete request.</param>
        [AllowAnonymous]
        [HttpPost("complete")]
        public async Task<IUserResult> CompleteTest([FromBody] TestCompleteRequest request)
        {
            var result = _calcService.CalculatePerformance<TestingResult>(
                request.TestingMaterial.Text,
                request.MistakesCount,
                request.Duration);

            string userId = _userService.GetUserId();

            if (userId is not null)
            {
                await _mediator.Send(new AddUserTestingResult(userId,
                    request.TestingMaterial.Id, result));
            }

            return result;
        }

        [HttpGet("get-greatest-result")]
        public async Task<TestingResult> GetGreatestTestingResult()
        {
            var userId = _userService.GetUserId();
            return await _mediator.Send(new GetGreatestTestingResult(userId));
        }
    }
}
