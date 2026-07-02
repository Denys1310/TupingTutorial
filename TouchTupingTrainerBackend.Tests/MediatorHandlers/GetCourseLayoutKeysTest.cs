namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetCourseLayoutKeysTest
{
    readonly ILayoutRepository _repoMock = Substitute.For<ILayoutRepository>();

    [Fact]
    public async Task Handle_ShouldReturnCollectionOfLayoutKeys()
    {
        // arrange.
        var courseId = 1;

        var keys = new List<LayoutKey>
        {
            new LayoutKey
            {
                Index = 1,
                Value = '\'',
                ShiftValue = '\"'
            },
            new LayoutKey
            {
                Index = 2,
                Value = ',',
                ShiftValue = '<'
            },
            new LayoutKey
            {
                Index = 3,
                Value = '.',
                ShiftValue = '>'
            },
            new LayoutKey
            {
                Index = 4,
                Value = 'p',
                ShiftValue = 'P'
            },
        };

        _repoMock
            .GetCourseLayoutKeysAsync(courseId)
            .Returns(keys);

        var request = new GetCourseLayoutKeys(courseId);
        var handler = new GetCourseLayoutKeysHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(keys, result);

        await _repoMock
            .Received(1)
            .GetCourseLayoutKeysAsync(courseId);
    }
}
