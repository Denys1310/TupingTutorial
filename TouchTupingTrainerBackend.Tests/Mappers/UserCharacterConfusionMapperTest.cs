namespace TouchTupingTrainerBackend.Tests.Mappers
{
    public class UserCharacterConfusionMapperTest
    {
        [Fact]
        public void Map_ShouldReturnMappedEntity()
        {
            // Arrange
            var rm = new Mock<DbDataReader>(MockBehavior.Strict);
            var expected = new UserCharacterConfusion
            {
                Id = 23,
                UserId = "user-42",
                LayoutId = 3,
                ExpectedCharacter = "\U0001F642",
                ActualCharacter = "e\u0301",
                SourceType = 1,
                Count = 9,
                UpdatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };

            rm.Setup(r => r.GetOrdinal("Id")).Returns(7);
            rm.Setup(r => r.GetInt32(7)).Returns(expected.Id);

            rm.Setup(r => r.GetOrdinal("UserId")).Returns(6);
            rm.Setup(r => r.GetString(6)).Returns(expected.UserId);

            rm.Setup(r => r.GetOrdinal("LayoutId")).Returns(5);
            rm.Setup(r => r.GetInt32(5)).Returns(expected.LayoutId);

            rm.Setup(r => r.GetOrdinal("ExpectedCharacter")).Returns(4);
            rm.Setup(r => r.GetString(4)).Returns(expected.ExpectedCharacter);

            rm.Setup(r => r.GetOrdinal("ActualCharacter")).Returns(3);
            rm.Setup(r => r.GetString(3)).Returns(expected.ActualCharacter);

            rm.Setup(r => r.GetOrdinal("SourceType")).Returns(2);
            rm.Setup(r => r.GetByte(2)).Returns(expected.SourceType);

            rm.Setup(r => r.GetOrdinal("Count")).Returns(1);
            rm.Setup(r => r.GetInt32(1)).Returns(expected.Count);

            rm.Setup(r => r.GetOrdinal("UpdatedAt")).Returns(0);
            rm.Setup(r => r.GetDateTime(0)).Returns(expected.UpdatedAt);

            // Act
            var result = UserCharacterConfusionMapper.Map(rm.Object);

            // Assert
            Assert.Equal(expected.Id, result.Id);
            Assert.Equal(expected.UserId, result.UserId);
            Assert.Equal(expected.LayoutId, result.LayoutId);
            Assert.Equal(expected.ExpectedCharacter, result.ExpectedCharacter);
            Assert.Equal(expected.ActualCharacter, result.ActualCharacter);
            Assert.Equal(expected.SourceType, result.SourceType);
            Assert.Equal(expected.Count, result.Count);
            Assert.Equal(expected.UpdatedAt, result.UpdatedAt);
            Assert.Equal(expected.UpdatedAt.Kind, result.UpdatedAt.Kind);
        }
    }
}
