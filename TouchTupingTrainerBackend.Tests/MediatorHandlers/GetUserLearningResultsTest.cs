namespace TouchTupingTrainerBackend.Tests.MediatorHandlers
{
    public class GetUserLearningResultsTest
    {
        readonly IUserResultRepository _repoMock = Substitute.For<IUserResultRepository>();

        [Fact]
        public async Task Handle_ShouldReturnCollectionWithUserLearningResults()
        {
            // arrange.
            var userId = "1";
            var courseId = 1;

            var learningResults = new List<LearningResult>()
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

            _repoMock
                .GetUserLearningResultsAsync(userId, courseId)
                .Returns(learningResults);

            var request = new GetUserLearningResults(userId, courseId);
            var handler = new GetUserLearningResultsHandler(_repoMock);

            // act.
            var result = await handler.Handle(request, CancellationToken.None);

            // assert.
            Assert.Equivalent(learningResults, result);

            await _repoMock
                .Received(1)
                .GetUserLearningResultsAsync(userId, courseId);
        }
    }
}
