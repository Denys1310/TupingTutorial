namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class AddUserLearningResultTest
{
    readonly IUserResultRepository _repoMock = Substitute.For<IUserResultRepository>();

    [Fact]
    public async Task Handle_ShouldAddUserLearningResult()
    {
        // arrange
        string userId = "1";

        var learningResult = new LearningResult
        {
            Id = 1,
            Accuracy = 98.50f,
            Speed = 210,
            ExerciseId = 1
        };

        var request = new AddUserLearningResult(userId, learningResult);
        var handler = new AddUserLearningResultHandler(_repoMock);

        // act
        await handler.Handle(request, CancellationToken.None);

        // assert 
        await _repoMock
            .Received(1)
            .AddUserLearningResultAsync(userId, learningResult);
    }
}
