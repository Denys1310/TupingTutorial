namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetCourseByIdTest
{
    readonly ICourseRepository _repoMock = Substitute.For<ICourseRepository>();

    [Fact]
    public async Task Handle_WithoutIncludes_ShouldReturnCourseWithoutLessonsAndExercises()
    {
        // arrange.
        var courseId = 1;
        var include = false;

        var course = new Course()
        {
            Id = 1,
            Title = "qwerty",
            Description = "layout qwerty (english)"
        };

        _repoMock
            .GetCourseByIdAsync(courseId, include)
            .Returns(course);

        var request = new GetCourseById(courseId, include);
        var handler = new GetCourseByIdHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(course, result);

        await _repoMock
            .Received(1)
            .GetCourseByIdAsync(courseId, include);
    }

    [Fact]
    public async Task Handle_WithIncludes_ShouldReturnCoursesWithLessonsAndExercises()
    {
        // arrange.
        var courseId = 1;
        var include = true;

        var course = new Course()
        {
            Id = 1,
            Title = "qwerty",
            Description = "layout qwerty (english)",
            Lessons = new List<Lesson>()
                {
                    new Lesson()
                    {
                        Id = 1,
                        Title = "Index keys",
                        Description = "This lesson will help you to master base ASDF JKL: keys",
                        CourseId = 1,
                        Exercises = new List<Exercise>()
                        {
                            new Exercise()
                            {
                                Id = 1,
                                Title = "Exercise 1, keys F and J",
                                StudySet = "fj jf fj fj jf fj ffjf fjjf jfjj",
                                LessonId = 1
                            }
                        }
                    }
                }
        };

        _repoMock
            .GetCourseByIdAsync(courseId, include)
            .Returns(course);

        var request = new GetCourseById(courseId, include);
        var handler = new GetCourseByIdHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(course, result);

        await _repoMock
            .Received(1)
            .GetCourseByIdAsync(courseId, include);
    }
}
