namespace TouchTupingTrainerBackend.Tests.Mappers
{
    public class SkillProfileSnapshotMapperTest
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Map_ShouldPreserveValuesAndNullableUserResultId(bool resultIsNull)
        {
            // Arrange
            var rm = new Mock<DbDataReader>(MockBehavior.Strict);
            var expected = new SkillProfileSnapshot
            {
                Id = 24,
                UserId = "user-42",
                LayoutId = 3,
                UserResultId = resultIsNull ? null : 345,
                ProfileData = " { \"characters\": [\"ї\", \"\\uD83D\\uDE42\"], \"score\": 1.250 }\r\n",
                AlgorithmVersion = "profile-1.0",
                CreatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };

            rm.Setup(r => r.GetOrdinal("Id")).Returns(6);
            rm.Setup(r => r.GetInt32(6)).Returns(expected.Id);

            rm.Setup(r => r.GetOrdinal("UserId")).Returns(5);
            rm.Setup(r => r.GetString(5)).Returns(expected.UserId);

            rm.Setup(r => r.GetOrdinal("LayoutId")).Returns(4);
            rm.Setup(r => r.GetInt32(4)).Returns(expected.LayoutId);

            rm.Setup(r => r.GetOrdinal("UserResultId")).Returns(3);
            rm.Setup(r => r.IsDBNull(3)).Returns(!expected.UserResultId.HasValue);
            if (expected.UserResultId.HasValue)
            {
                rm.Setup(r => r.GetInt32(3)).Returns(expected.UserResultId.Value);
            }

            rm.Setup(r => r.GetOrdinal("ProfileData")).Returns(2);
            rm.Setup(r => r.GetString(2)).Returns(expected.ProfileData);

            rm.Setup(r => r.GetOrdinal("AlgorithmVersion")).Returns(1);
            rm.Setup(r => r.GetString(1)).Returns(expected.AlgorithmVersion);

            rm.Setup(r => r.GetOrdinal("CreatedAt")).Returns(0);
            rm.Setup(r => r.GetDateTime(0)).Returns(expected.CreatedAt);

            // Act
            var result = SkillProfileSnapshotMapper.Map(rm.Object);

            // Assert
            Assert.Equal(expected.Id, result.Id);
            Assert.Equal(expected.UserId, result.UserId);
            Assert.Equal(expected.LayoutId, result.LayoutId);
            Assert.Equal(expected.UserResultId, result.UserResultId);
            Assert.Equal(expected.ProfileData, result.ProfileData);
            Assert.Equal(expected.AlgorithmVersion, result.AlgorithmVersion);
            Assert.Equal(expected.CreatedAt, result.CreatedAt);
            Assert.Equal(expected.CreatedAt.Kind, result.CreatedAt.Kind);
        }
    }
}
