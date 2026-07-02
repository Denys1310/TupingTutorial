namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetRandomTestingMaterialTest
{
    readonly ITestRepository _repoMock = Substitute.For<ITestRepository>();

    [Fact]
    public async Task Handle_ShouldReturnRandomTestSet()
    {
        // arrange.
        var layoutId = 1;

        var testSets = new List<TestingMaterial>
        {
            new TestingMaterial
            {
                Id = 1,
                Text = "toeu grocg oneu oe8rg"
            }
        };

        _repoMock
            .GetTestingMaterialsAsync(layoutId)
            .Returns(testSets);

        var request = new GetRandomTestingMaterial(layoutId);
        var handler = new GetRandomTestingMaterialHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(testSets[0], result);

        await _repoMock
            .Received(1)
            .GetTestingMaterialsAsync(layoutId);
    }
}
