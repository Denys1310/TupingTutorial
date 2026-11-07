using TouchTupingTrainerBackend.Tests.Repositories;

namespace TouchTupingTrainerBackend.Tests.Controllers;

public class UserResultCompletionTest
{
    [Fact]
    public async Task Exercise_ReturnsPersistedIdAndUpdatesProgressAfterReaderCloses()
    {
        var reader = AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 42));
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertNewUserResult", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(reader);
        var handler = new AddUserLearningResultHandler(new UserResultRepository(helper.Object));
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        mediator.Setup(m => m.Send(It.IsAny<CalculateUserResult>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserResult { Accuracy = 98.5f, Speed = 210 });
        mediator.Setup(m => m.Send(It.IsAny<GetUserId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("user-a");
        mediator.Setup(m => m.Send(It.IsAny<AddUserLearningResult>(), It.IsAny<CancellationToken>()))
            .Returns((AddUserLearningResult request, CancellationToken token) => handler.Handle(request, token));
        mediator.Setup(m => m.Send(It.Is<UpsertUserCourseProgress>(r => r.UserId == "user-a" && r.CourseId == 3),
                It.IsAny<CancellationToken>()))
            .Callback(() => Assert.True(reader.IsClosed))
            .Returns(Task.CompletedTask);

        var result = await new TutorialController(mediator.Object).CompleteExercise(new ExerciseCompleteRequest
        {
            Exercise = new Exercise { Id = 7, StudySet = "abc" }, CourseId = 3, Duration = 10
        });

        Assert.Equal(42, result.Id);
        Assert.Equal(7, result.ExerciseId);
        Assert.Equal(98.5f, result.Accuracy);
        Assert.Equal(210, result.Speed);
        mediator.Verify(m => m.Send(It.IsAny<UpsertUserCourseProgress>(), It.IsAny<CancellationToken>()), Times.Once);
        mediator.VerifyAll();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Testing_PersistsOnlyForAuthenticatedUser(bool authenticated)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        if (authenticated)
            helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertNewUserResult", It.IsAny<SqlParameter[]>()))
                .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 43)));
        var handler = new AddUserTestingResultHandler(new UserResultRepository(helper.Object));
        var mediator = new Mock<IMediator>(MockBehavior.Strict);
        mediator.Setup(m => m.Send(It.IsAny<CalculateUserResult>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserResult { Accuracy = 99f, Speed = 200 });
        mediator.Setup(m => m.Send(It.IsAny<GetUserId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(authenticated ? "user-a" : null);
        if (authenticated)
            mediator.Setup(m => m.Send(It.IsAny<AddUserTestingResult>(), It.IsAny<CancellationToken>()))
                .Returns((AddUserTestingResult request, CancellationToken token) => handler.Handle(request, token));

        var result = await new TestController(mediator.Object).CompleteTest(new TestCompleteRequest
        {
            TestingMaterial = new TestingMaterial { Id = 9, Text = "abc" }, Duration = 10
        });

        Assert.Equal(authenticated ? 43 : 0, result.Id);
        Assert.Equal(99f, result.Accuracy);
        Assert.Equal(200, result.Speed);
        if (!authenticated) Assert.Equal(default(DateOnly), result.CreatedAt);
        mediator.Verify(m => m.Send(It.IsAny<AddUserTestingResult>(), It.IsAny<CancellationToken>()),
            authenticated ? Times.Once() : Times.Never());
        mediator.Verify(m => m.Send(It.IsAny<UpsertUserCourseProgress>(), It.IsAny<CancellationToken>()), Times.Never);
        mediator.VerifyAll();
        helper.VerifyAll();
    }
}
