namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetCoursesTest
{
    readonly ICourseRepository _repoMock = Substitute.For<ICourseRepository>();

    [Fact]
    public async Task Handle_ShouldReturnACollectionWithCourses()
    {
        // arrange.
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
            .GetCoursesAsync()
            .Returns(courses);

        var request = new GetCourses();
        var handler = new GetCoursesHandler(_repoMock);

        // act.
        var result = handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(courses, result.Result);

        await _repoMock
            .Received(1)
            .GetCoursesAsync();
    }
}
