namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class UpsertUserCourseProgressTest
{
    readonly IProgressRepository _repoMock = Substitute.For<IProgressRepository>();

    [Fact]
    public async Task Handle_ShouldUpsertUserCourseProgress()
    {
        // arrange.
        var userId = "1";
        var courseId = 1;

        var request = new UpsertUserCourseProgress(userId, courseId);
        var handler = new UpsertUserCourseProgressHandler(_repoMock);

        // act.
        await handler.Handle(request, CancellationToken.None);

        // assert.
        await _repoMock
            .Received(1)
            .UpsertUserCourseProgressAsync(userId, courseId);
    }
}
