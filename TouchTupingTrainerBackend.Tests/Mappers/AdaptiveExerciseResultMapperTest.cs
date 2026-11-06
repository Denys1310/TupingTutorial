namespace TouchTupingTrainerBackend.Tests.Mappers
{
    public class AdaptiveExerciseResultMapperTest
    {
        [Fact]
        public void Map_ShouldReturnMappedEntity()
        {
            // Arrange
            var rm = new Mock<DbDataReader>(MockBehavior.Strict);
            var expected = new AdaptiveExerciseResult
            {
                Id = 18,
                AdaptiveExerciseId = 17,
                UserId = "user-42",
                Accuracy = 98.75m,
                Speed = 12345678.91m,
                StartedAt = new DateTime(2026, 11, 6, 12, 34, 56, 123, DateTimeKind.Unspecified),
                CompletedAt = new DateTime(2026, 11, 6, 12, 35, 57, 456, DateTimeKind.Unspecified)
            };

            rm.Setup(r => r.GetOrdinal("Id")).Returns(6);
            rm.Setup(r => r.GetInt32(6)).Returns(expected.Id);

            rm.Setup(r => r.GetOrdinal("AdaptiveExerciseId")).Returns(5);
            rm.Setup(r => r.GetInt32(5)).Returns(expected.AdaptiveExerciseId);

            rm.Setup(r => r.GetOrdinal("UserId")).Returns(4);
            rm.Setup(r => r.GetString(4)).Returns(expected.UserId);

            rm.Setup(r => r.GetOrdinal("Accuracy")).Returns(3);
            rm.Setup(r => r.GetDecimal(3)).Returns(expected.Accuracy);

            rm.Setup(r => r.GetOrdinal("Speed")).Returns(2);
            rm.Setup(r => r.GetDecimal(2)).Returns(expected.Speed);

            rm.Setup(r => r.GetOrdinal("StartedAt")).Returns(1);
            rm.Setup(r => r.GetDateTime(1)).Returns(expected.StartedAt);

            rm.Setup(r => r.GetOrdinal("CompletedAt")).Returns(0);
            rm.Setup(r => r.GetDateTime(0)).Returns(expected.CompletedAt);

            // Act
            var result = AdaptiveExerciseResultMapper.Map(rm.Object);

            // Assert
            Assert.Equal(expected.Id, result.Id);
            Assert.Equal(expected.AdaptiveExerciseId, result.AdaptiveExerciseId);
            Assert.Equal(expected.UserId, result.UserId);
            Assert.Equal(expected.Accuracy, result.Accuracy);
            Assert.Equal(expected.Speed, result.Speed);
            Assert.Equal(expected.StartedAt, result.StartedAt);
            Assert.Equal(expected.StartedAt.Kind, result.StartedAt.Kind);
            Assert.Equal(expected.CompletedAt, result.CompletedAt);
            Assert.Equal(expected.CompletedAt.Kind, result.CompletedAt.Kind);
        }
    }
}
