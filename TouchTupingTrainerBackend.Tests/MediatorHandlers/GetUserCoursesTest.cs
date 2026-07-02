namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetUserCoursesTest
{
    readonly IProgressRepository _repoMock = Substitute.For<IProgressRepository>();

    [Fact]
    public async Task Handle_ShouldReturnCollectionWithCourses()
    {
        // arrange.
        var userId = "1";

        var courses = new List<Course>()
        {
            new Course()
            {
                Id = 1,
                Title = "qwerty",
                Description = "layout qwerty (english)",
            },
            new Course()
            {
                Id = 2,
                Title = "dvorak",
                Description = "layout qwerty (dvorak)",
            },
            new Course()
            {
                Id = 3,
                Title = "azerty",
                Description = "layout qwerty (azerty)",
            }
        };

        _repoMock
            .GetUserCoursesAsync(userId)
            .Returns(courses);

        var request = new GetUserCourses(userId);
        var handler = new GetUserCoursesHandler(_repoMock);

        // act.
        var result = handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(courses, result.Result);

        await _repoMock
            .Received(1)
            .GetUserCoursesAsync(userId);
    }
}
