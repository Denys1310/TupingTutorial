namespace TouchTupingTrainerBackend.Tests.Controllers;

public class TutorialControllerTest
{
    readonly TutorialController _controller;
    readonly Mock<IMediator> _mediatorMock;

    public TutorialControllerTest()
    {
        _mediatorMock = new Mock<IMediator>();
        _controller = new TutorialController(_mediatorMock.Object);
    }

    readonly List<Course> _expectedCourses = new List<Course>()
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

    readonly Course _expectedCourseWithIncludes = new Course()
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

    readonly Course _expectedCourse = new Course()
    {
        Id = 1,
        Title = "qwerty",
        Description = "layout qwerty (english)"
    };

    readonly Exercise _expectedExercise = new Exercise()
    {
        Id = 1,
        Title = "Exercise 1, keys F and J",
        StudySet = "fj jf fj fj jf fj ffjf fjjf jfjj",
        LessonId = 1
    };

    readonly List<LearningResult> _expectedLearningResults = new List<LearningResult>()
    {
        new LearningResult
        {
            Id = 1,
            Accuracy = 98.50f,
            Speed = 210,
            ExerciseId = 1
        },
        new LearningResult
        {
            Id = 2,
            Accuracy = 85f,
            Speed = 179,
            ExerciseId = 2
        },
        new LearningResult
        {
            Id = 1,
            Accuracy = 100f,
            Speed = 330,
            ExerciseId = 3
        }
    };

    readonly UserResult _expectedLearningResult = new UserResult
    {
        Accuracy = 98.50f,
        Speed = 210
    };

    [Fact]
    public async Task GetCourses_SholdReturnAListWithCourses()
    {
        // arrange
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCourses>(), CancellationToken.None))
            .ReturnsAsync(_expectedCourses);

        // act
        var result = await _controller.GetCourses();

        // assert
        result.Should().BeEquivalentTo(_expectedCourses);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetCourses>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetCourseWithIncludes_ShouldReturnCourseWithLessonsAndExercisesById()
    {
        // arrange
        var courseId = 1;

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCourseById>(), CancellationToken.None))
            .ReturnsAsync(_expectedCourseWithIncludes);

        // act
        var result = await _controller.GetCourseWithIncludes(courseId);

        // assert
        result.Should().BeEquivalentTo(_expectedCourseWithIncludes);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetCourseById>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetCourse_ShouldReturnACourseById()
    {
        // arrange
        var courseId = 1;

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCourseById>(), CancellationToken.None))
            .ReturnsAsync(_expectedCourse);

        // act
        var result = await _controller.GetCourse(courseId);

        // assert
        result.Should().BeEquivalentTo(_expectedCourse);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetCourseById>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetLearningResults_ShouldReturnAListWithUserLearningResults()
    {
        // arrange
        var courseId = 1;
        var userId = "1";

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserLearningResults>(), CancellationToken.None))
            .ReturnsAsync(_expectedLearningResults);

        // act
        var result = await _controller.GetLearningResults(courseId);

        // assert
        result.Should().BeEquivalentTo(_expectedLearningResults);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserLearningResults>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetCurrentExercise_ShouldReturnCurrentUserExercise()
    {
        // arrange
        var courseId = 1;
        var userId = "1";
        int? exerciseId = null;

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetCurrentExercise>(), CancellationToken.None))
            .ReturnsAsync(_expectedExercise);

        // act
        var result = await _controller.GetCurrentUserExercise(courseId, exerciseId);

        // assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(_expectedExercise);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetCurrentExercise>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task CompleleExercise_ShouldCompleteAnExerciseAndReturnResult()
    {
        // arrange
        var request = new ExerciseCompleteRequest
        {
            Exercise = new Exercise
            {
                Id = 1,
                StudySet = "oethu oetuif naosencu",
                Title = "Title",
                LessonId = 1
            },
            Duration = 35,
            MistakesCount = 1,
            CourseId = 1
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None))
            .ReturnsAsync(_expectedLearningResult);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserLearningResults>(), CancellationToken.None))
            .ReturnsAsync(_expectedLearningResults);

        // act
        var resourse = await _controller.CompleteExercise(request);

        // assert
        resourse.Should().BeEquivalentTo(_expectedLearningResult);

        _mediatorMock.Verify(m => m.Send(It.IsAny<CalculateUserResult>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<AddUserLearningResult>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<UpsertUserCourseProgress>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task RegisterUserCourse_ShouldRegisterUserCourseAndReturnOkResult()
    {
        // arrange
        var courseId = 1;

        // act
        var result = await _controller.RegisterUserCourse(courseId);

        // assert
        result.Should().BeOfType<OkResult>();

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<UpsertUserCourseProgress>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task GetUserCourses_ShouldGetAllUserCourses()
    {
        // arrange
        var userId = "1";

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None))
            .ReturnsAsync(userId);
        _mediatorMock.Setup(m => m.Send(It.IsAny<GetUserCourses>(), CancellationToken.None))
            .ReturnsAsync(_expectedCourses);

        // act
        var result = await _controller.GetUserCourses();

        // assert
        result.Should().BeEquivalentTo(_expectedCourses);

        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserId>(), CancellationToken.None), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.IsAny<GetUserCourses>(), CancellationToken.None), Times.Once);
    }
}
