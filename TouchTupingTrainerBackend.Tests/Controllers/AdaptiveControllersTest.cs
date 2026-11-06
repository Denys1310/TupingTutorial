namespace TouchTupingTrainerBackend.Tests.Controllers;

public class AdaptiveControllersTest
{
    [Theory]
    [InlineData("exercises")]
    [InlineData("exercise")]
    [InlineData("createExercise")]
    [InlineData("results")]
    [InlineData("createResult")]
    [InlineData("characters")]
    [InlineData("combinations")]
    [InlineData("confusions")]
    [InlineData("snapshots")]
    public async Task MissingUserId_ShouldReturnUnauthorizedWithoutSendingOperation(string endpoint)
    {
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        mediator.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None)).ReturnsAsync((string?)null);
        var exercises = new AdaptiveExercisesController(mediator.Object);
        var learning = new AdaptiveLearningController(mediator.Object);

        IActionResult? result = endpoint switch
        {
            "exercises" => (await exercises.GetExercises(new AdaptiveExerciseListRequest())).Result,
            "exercise" => (await exercises.GetExercise(new AdaptiveExerciseDetailRequest { Id = 1 })).Result,
            "createExercise" => (await exercises.CreateExercise(AdaptiveApiTestData.ExerciseRequest())).Result,
            "results" => (await exercises.GetResults(new AdaptiveExerciseResultHistoryRequest())).Result,
            "createResult" => (await exercises.CreateResult(AdaptiveApiTestData.ResultRequest())).Result,
            "characters" => (await learning.GetCharacterSkills(new SkillStatisticsRequest())).Result,
            "combinations" => (await learning.GetCombinationSkills(new SkillStatisticsRequest())).Result,
            "confusions" => (await learning.GetCharacterConfusions(new SkillStatisticsRequest())).Result,
            "snapshots" => (await learning.GetProfileSnapshots(new SkillProfileSnapshotListRequest())).Result,
            _ => throw new ArgumentException(nameof(endpoint))
        };

        Assert.IsType<UnauthorizedResult>(result);
        mediator.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        mediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateExercise_ShouldUseAuthenticatedUserAndReturnCreatedId()
    {
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        mediator.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None)).ReturnsAsync("user-a");
        var input = AdaptiveApiTestData.ExerciseRequest();
        mediator.Setup(m => m.Send(It.Is<CreateAdaptiveExercise>(r => r.UserId == "user-a" && r.Exercise == input), CancellationToken.None))
            .ReturnsAsync(42);
        var controller = new AdaptiveExercisesController(mediator.Object);

        var response = await controller.CreateExercise(input);

        var created = Assert.IsType<CreatedAtActionResult>(response.Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(nameof(AdaptiveExercisesController.GetExercise), created.ActionName);
        Assert.Equal(42, created.RouteValues!["id"]);
        Assert.Equal(42, Assert.IsType<CreatedIdResponse>(created.Value).Id);
        mediator.VerifyAll();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CreateResult_ShouldReturnCreatedOrNotFound(bool owned)
    {
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        mediator.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None)).ReturnsAsync("user-a");
        mediator.Setup(m => m.Send(It.Is<CreateAdaptiveExerciseResult>(r => r.UserId == "user-a"), CancellationToken.None))
            .ReturnsAsync(owned ? 43 : (int?)null);
        var controller = new AdaptiveExercisesController(mediator.Object);

        var response = await controller.CreateResult(AdaptiveApiTestData.ResultRequest());

        if (owned)
        {
            var created = Assert.IsType<CreatedAtActionResult>(response.Result);
            Assert.Equal(43, Assert.IsType<CreatedIdResponse>(created.Value).Id);
            Assert.Equal(nameof(AdaptiveExercisesController.GetResults), created.ActionName);
        }
        else
        {
            Assert.IsType<NotFoundResult>(response.Result);
        }
        mediator.VerifyAll();
    }
}
