namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetGreatestTestingResultTest
{
    readonly IUserResultRepository _repoMock = Substitute.For<IUserResultRepository>();

    [Fact]
    public async Task Handle_ShouldReturnGreatestUserTestingResult()
    {
        // arrange.
        var userId = "1";

        var userResults = new List<TestingResult>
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

        var expectedResult = new TestingResult
        {
            Id = 3,
            Accuracy = 98.75f,
            Speed = 300
        };

        _repoMock
            .GetUserTestingResultsAsync(userId)
            .Returns(userResults);

        var request = new GetGreatestTestingResult(userId);
        var handler = new GetGreatestTestingResultHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(expectedResult, result);

        await _repoMock
            .Received(1)
            .GetUserTestingResultsAsync(userId);
    }
}
