namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetUserTestingResultsTest
{
    readonly IUserResultRepository _repoMock = Substitute.For<IUserResultRepository>();

    [Fact]
    public async Task Handle_ShouldReturnCollectionOfUserTestingResults()
    {
        // arrange.
        var userId = "1";

        var results = new List<TestingResult>
        {
            new TestingResult
            {
                Id = 1,
                Accuracy = 97f,
                Speed = 180
            },
            new TestingResult
            {
                Id = 2,
                Accuracy = 78.50f,
                Speed = 280
            },
            new TestingResult
            {
                Id = 3,
                Accuracy = 98.75f,
                Speed = 300
            }
        };

        _repoMock
            .GetUserTestingResultsAsync(userId)
            .Returns(results);

        var request = new GetUserTestingResults(userId);
        var handler = new GetUserTestingResultsHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(results, result);

        await _repoMock
            .Received(1)
            .GetUserTestingResultsAsync(userId);
    }
}
