namespace TouchTupingTrainerBackend.Tests.Mappers
{
    public class AdaptiveExerciseMapperTest
    {
        [Fact]
        public void Map_ShouldReturnMappedEntity()
        {
            // Arrange
            var rm = new Mock<DbDataReader>(MockBehavior.Strict);
            var expected = new AdaptiveExercise
            {
                Id = 17,
                StudySet = "  ї\U0001F642e\u0301\r\n  ",
                UserId = "user-42",
                LayoutId = 3,
                Strategy = "targeted",
                StrategyVersion = "1.2",
                TargetCharacters = " [ \"ї\", \"\\uD83D\\uDE42\" ] ",
                TargetCombinations = "[ \"їé\" ]",
                GenerationParameters = "{ \"weight\": 1.250, \"nested\": { \"enabled\": true } }\r\n",
                CreatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };

            rm.Setup(r => r.GetOrdinal("Id")).Returns(9);
            rm.Setup(r => r.GetInt32(9)).Returns(expected.Id);

            rm.Setup(r => r.GetOrdinal("StudySet")).Returns(8);
            rm.Setup(r => r.GetString(8)).Returns(expected.StudySet);

            rm.Setup(r => r.GetOrdinal("UserId")).Returns(7);
            rm.Setup(r => r.GetString(7)).Returns(expected.UserId);

            rm.Setup(r => r.GetOrdinal("LayoutId")).Returns(6);
            rm.Setup(r => r.GetInt32(6)).Returns(expected.LayoutId);

            rm.Setup(r => r.GetOrdinal("Strategy")).Returns(5);
            rm.Setup(r => r.GetString(5)).Returns(expected.Strategy);

            rm.Setup(r => r.GetOrdinal("StrategyVersion")).Returns(4);
            rm.Setup(r => r.GetString(4)).Returns(expected.StrategyVersion);

            rm.Setup(r => r.GetOrdinal("TargetCharacters")).Returns(3);
            rm.Setup(r => r.GetString(3)).Returns(expected.TargetCharacters);

            rm.Setup(r => r.GetOrdinal("TargetCombinations")).Returns(2);
            rm.Setup(r => r.GetString(2)).Returns(expected.TargetCombinations);

            rm.Setup(r => r.GetOrdinal("GenerationParameters")).Returns(1);
            rm.Setup(r => r.GetString(1)).Returns(expected.GenerationParameters);

            rm.Setup(r => r.GetOrdinal("CreatedAt")).Returns(0);
            rm.Setup(r => r.GetDateTime(0)).Returns(expected.CreatedAt);

            // Act
            var result = AdaptiveExerciseMapper.Map(rm.Object);

            // Assert
            Assert.Equal(expected.Id, result.Id);
            Assert.Equal(expected.StudySet, result.StudySet);
            Assert.Equal(expected.UserId, result.UserId);
            Assert.Equal(expected.LayoutId, result.LayoutId);
            Assert.Equal(expected.Strategy, result.Strategy);
            Assert.Equal(expected.StrategyVersion, result.StrategyVersion);
            Assert.Equal(expected.TargetCharacters, result.TargetCharacters);
            Assert.Equal(expected.TargetCombinations, result.TargetCombinations);
            Assert.Equal(expected.GenerationParameters, result.GenerationParameters);
            Assert.Equal(expected.CreatedAt, result.CreatedAt);
            Assert.Equal(expected.CreatedAt.Kind, result.CreatedAt.Kind);
        }
    }
}
