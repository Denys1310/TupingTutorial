namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class GetCurrentExerciseTest
{
    readonly IProgressRepository _repoMock = Substitute.For<IProgressRepository>();

    [Fact]
    public async Task Handle_ShouldReturnCurrentUserExercise()
    {
        // arrange.
        var userId = "1";
        var courseId = 1;
        int? exerciseId = null;

        var exercise = new Exercise()
        {
            Id = 1,
            Title = "Exercise 1, keys F and J",
            StudySet = "fj jf fj fj jf fj ffjf fjjf jfjj",
            LessonId = 1
        };

        _repoMock
            .GetCurrentExerciseAsync(userId, courseId)
            .Returns(exercise);

        var request = new GetCurrentExercise(userId, courseId, exerciseId);
        var handler = new GetCurrentExerciseHandler(_repoMock);

        // act.
        var result = await handler.Handle(request, CancellationToken.None);

        // assert.
        Assert.Equivalent(exercise, result);

        await _repoMock
            .Received(1)
            .GetCurrentExerciseAsync(userId, courseId);
    }
}
