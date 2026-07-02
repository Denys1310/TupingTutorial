namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetAllLayoutsTest
{
    readonly ILayoutRepository _repoMock = Substitute.For<ILayoutRepository>();

    [Fact]
    public async Task Handle_ShouldReturnACollectionOfLayouts()
    {
        // arrange.
        var layouts = new List<Layout>
        {
            new Layout
            {
                LayoutId = 1,
                Name = "DVORAK"
            },
            new Layout
            {
                LayoutId = 2,
                Name = "QWERTY"
            }
        };

        _repoMock
            .GetAllLayoutsAsync()
            .Returns(layouts);

        var request = new GetAllLayouts();
        var handler = new GetAllLayoutsHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(layouts, result);

        await _repoMock
            .Received(1)
            .GetAllLayoutsAsync();
    }
}
