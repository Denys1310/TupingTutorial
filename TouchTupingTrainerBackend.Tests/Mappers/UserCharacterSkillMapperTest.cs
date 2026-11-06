namespace TouchTupingTrainerBackend.Tests.Mappers
{
    public class UserCharacterSkillMapperTest
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(true, true)]
        public void Map_ShouldPreserveValuesAndNullableStatistics(bool latencyIsNull, bool difficultyIsNull)
        {
            // Arrange
            var rm = new Mock<DbDataReader>(MockBehavior.Strict);
            var expected = new UserCharacterSkill
            {
                Id = 21,
                UserId = "user-42",
                LayoutId = 3,
                Character = "\U0001F642e\u0301",
                SourceType = 3,
                TotalAttempts = 123,
                ErrorCount = 7,
                AverageLatencyMs = latencyIsNull ? null : 123.4567890123,
                DifficultyScore = difficultyIsNull ? null : 0.1234567890123,
                UpdatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };

            rm.Setup(r => r.GetOrdinal("Id")).Returns(9);
            rm.Setup(r => r.GetInt32(9)).Returns(expected.Id);

            rm.Setup(r => r.GetOrdinal("UserId")).Returns(8);
            rm.Setup(r => r.GetString(8)).Returns(expected.UserId);

            rm.Setup(r => r.GetOrdinal("LayoutId")).Returns(7);
            rm.Setup(r => r.GetInt32(7)).Returns(expected.LayoutId);

            rm.Setup(r => r.GetOrdinal("Character")).Returns(6);
            rm.Setup(r => r.GetString(6)).Returns(expected.Character);

            rm.Setup(r => r.GetOrdinal("SourceType")).Returns(5);
            rm.Setup(r => r.GetByte(5)).Returns(expected.SourceType);

            rm.Setup(r => r.GetOrdinal("TotalAttempts")).Returns(4);
            rm.Setup(r => r.GetInt32(4)).Returns(expected.TotalAttempts);

            rm.Setup(r => r.GetOrdinal("ErrorCount")).Returns(3);
            rm.Setup(r => r.GetInt32(3)).Returns(expected.ErrorCount);

            rm.Setup(r => r.GetOrdinal("AverageLatencyMs")).Returns(2);
            rm.Setup(r => r.IsDBNull(2)).Returns(!expected.AverageLatencyMs.HasValue);
            if (expected.AverageLatencyMs.HasValue)
            {
                rm.Setup(r => r.GetDouble(2)).Returns(expected.AverageLatencyMs.Value);
            }

            rm.Setup(r => r.GetOrdinal("DifficultyScore")).Returns(1);
            rm.Setup(r => r.IsDBNull(1)).Returns(!expected.DifficultyScore.HasValue);
            if (expected.DifficultyScore.HasValue)
            {
                rm.Setup(r => r.GetDouble(1)).Returns(expected.DifficultyScore.Value);
            }

            rm.Setup(r => r.GetOrdinal("UpdatedAt")).Returns(0);
            rm.Setup(r => r.GetDateTime(0)).Returns(expected.UpdatedAt);

            // Act
            var result = UserCharacterSkillMapper.Map(rm.Object);

            // Assert
            Assert.Equal(expected.Id, result.Id);
            Assert.Equal(expected.UserId, result.UserId);
            Assert.Equal(expected.LayoutId, result.LayoutId);
            Assert.Equal(expected.Character, result.Character);
            Assert.Equal(expected.SourceType, result.SourceType);
            Assert.Equal(expected.TotalAttempts, result.TotalAttempts);
            Assert.Equal(expected.ErrorCount, result.ErrorCount);
            Assert.Equal(expected.AverageLatencyMs, result.AverageLatencyMs);
            Assert.Equal(expected.DifficultyScore, result.DifficultyScore);
            Assert.Equal(expected.UpdatedAt, result.UpdatedAt);
            Assert.Equal(expected.UpdatedAt.Kind, result.UpdatedAt.Kind);
        }
    }
}
