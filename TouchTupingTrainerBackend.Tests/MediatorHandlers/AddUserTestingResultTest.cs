namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class AddUserTestingResultTest
{
    readonly IUserResultRepository _repoMock = Substitute.For<IUserResultRepository>();

    [Fact]
    public async Task Handle_ShouldAddUserTestingResult()
    {
        // arrange
        var userId = "1";
        var testId = 1;
        var testingResult = new TestingResult
        {
            Id = 1,
            Accuracy = 78.22f,
            Speed = 180
        };

        var request = new AddUserTestingResult(userId, testId, testingResult);
        var handler = new AddUserTestingResultHandler(_repoMock);

        // act
        await handler.Handle(request, CancellationToken.None);

        // assert
        await _repoMock
            .Received(1)
            .AddUserTestingResultAsync(userId, testId, testingResult);
    }
}
