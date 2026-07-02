namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class CalculateUserResultTest
{
    readonly Mock<ICalcService> _serviceMock = new Mock<ICalcService>();

    [Fact]
    public async Task Handle_ShouldCalculateUserResultResult()
    {
        // arrange.
        var resourse = "tnhaoeu hadeu niaoeu naehu eahodut naoetshu anehu";
        var mistakesCount = 2;
        var duration = 25;

        var learningResult = new UserResult
        {
            Accuracy = 98.50f,
            Speed = 210
        };

        _serviceMock
            .Setup(s => s.CalculatePerformance(resourse, mistakesCount, duration))
            .Returns(learningResult);

        var request = new CalculateUserResult(resourse, mistakesCount, duration);
        var handler = new CalculateUserResultHandler(_serviceMock.Object);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(learningResult, result);

        _serviceMock
            .Verify(s => s.CalculatePerformance(resourse, mistakesCount, duration),
            Times.Once);
    }
}
