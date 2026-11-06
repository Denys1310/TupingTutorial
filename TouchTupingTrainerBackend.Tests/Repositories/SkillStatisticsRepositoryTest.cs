using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories
{
    public class SkillStatisticsRepositoryTest
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetUserCharacterSkillsAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? layoutId = useFilters ? 3 : null;
            byte? sourceType = useFilters ? (byte)3 : null;
            var expected = new UserCharacterSkill
            {
                Id = 21,
                UserId = "user-42",
                LayoutId = 3,
                Character = "\U0001F642e\u0301",
                SourceType = 3,
                TotalAttempts = 123,
                ErrorCount = 7,
                AverageLatencyMs = (double?)null,
                DifficultyScore = (double?)0.2345678901234,
                UpdatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("Character", typeof(string), expected.Character),
                ("SourceType", typeof(byte), expected.SourceType),
                ("TotalAttempts", typeof(int), expected.TotalAttempts),
                ("ErrorCount", typeof(int), expected.ErrorCount),
                ("AverageLatencyMs", typeof(double), (object?)expected.AverageLatencyMs ?? DBNull.Value),
                ("DifficultyScore", typeof(double), (object?)expected.DifficultyScore ?? DBNull.Value),
                ("UpdatedAt", typeof(DateTime), expected.UpdatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectUserCharacterSkills", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new SkillStatisticsRepository(helper.Object);

            var result = await repo.GetUserCharacterSkillsAsync(userId, layoutId, sourceType);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(3, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, (object?)layoutId ?? DBNull.Value);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@SourceType", SqlDbType.TinyInt, (object?)sourceType ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectUserCharacterSkills", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetUserCharacterSkillsAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new SkillStatisticsRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetUserCharacterSkillsAsync(userId!, null, null));

            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetUserCombinationSkillsAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? layoutId = useFilters ? 3 : null;
            byte? sourceType = useFilters ? (byte)3 : null;
            var expected = new UserCombinationSkill
            {
                Id = 22,
                UserId = "user-42",
                LayoutId = 3,
                Combination = "ї\U0001F642e\u0301",
                SourceType = 2,
                TotalAttempts = 234,
                ErrorCount = 8,
                AverageLatencyMs = (double?)null,
                DifficultyScore = (double?)0.2345678901234,
                UpdatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("Combination", typeof(string), expected.Combination),
                ("SourceType", typeof(byte), expected.SourceType),
                ("TotalAttempts", typeof(int), expected.TotalAttempts),
                ("ErrorCount", typeof(int), expected.ErrorCount),
                ("AverageLatencyMs", typeof(double), (object?)expected.AverageLatencyMs ?? DBNull.Value),
                ("DifficultyScore", typeof(double), (object?)expected.DifficultyScore ?? DBNull.Value),
                ("UpdatedAt", typeof(DateTime), expected.UpdatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectUserCombinationSkills", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new SkillStatisticsRepository(helper.Object);

            var result = await repo.GetUserCombinationSkillsAsync(userId, layoutId, sourceType);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(3, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, (object?)layoutId ?? DBNull.Value);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@SourceType", SqlDbType.TinyInt, (object?)sourceType ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectUserCombinationSkills", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetUserCombinationSkillsAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new SkillStatisticsRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetUserCombinationSkillsAsync(userId!, null, null));

            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetUserCharacterConfusionsAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? layoutId = useFilters ? 3 : null;
            byte? sourceType = useFilters ? (byte)3 : null;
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
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("ExpectedCharacter", typeof(string), expected.ExpectedCharacter),
                ("ActualCharacter", typeof(string), expected.ActualCharacter),
                ("SourceType", typeof(byte), expected.SourceType),
                ("Count", typeof(int), expected.Count),
                ("UpdatedAt", typeof(DateTime), expected.UpdatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectUserCharacterConfusions", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new SkillStatisticsRepository(helper.Object);

            var result = await repo.GetUserCharacterConfusionsAsync(userId, layoutId, sourceType);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(3, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, (object?)layoutId ?? DBNull.Value);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@SourceType", SqlDbType.TinyInt, (object?)sourceType ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectUserCharacterConfusions", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetUserCharacterConfusionsAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new SkillStatisticsRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetUserCharacterConfusionsAsync(userId!, null, null));

            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetSkillProfileSnapshotsAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? layoutId = useFilters ? 3 : null;
            var expected = new SkillProfileSnapshot
            {
                Id = 24,
                UserId = "user-42",
                LayoutId = 3,
                UserResultId = (int?)345,
                ProfileData = " { \"characters\": [\"ї\", \"\\uD83D\\uDE42\"], \"score\": 1.250 }\r\n",
                AlgorithmVersion = "profile-1.0",
                CreatedAt = new DateTime(2026, 11, 6, 12, 34, 56, 789, DateTimeKind.Unspecified)
            };
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("UserResultId", typeof(int), (object?)expected.UserResultId ?? DBNull.Value),
                ("ProfileData", typeof(string), expected.ProfileData),
                ("AlgorithmVersion", typeof(string), expected.AlgorithmVersion),
                ("CreatedAt", typeof(DateTime), expected.CreatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectSkillProfileSnapshots", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new SkillStatisticsRepository(helper.Object);

            var result = await repo.GetSkillProfileSnapshotsAsync(userId, layoutId);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(2, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, (object?)layoutId ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectSkillProfileSnapshots", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetSkillProfileSnapshotsAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new SkillStatisticsRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetSkillProfileSnapshotsAsync(userId!, null));

            helper.VerifyNoOtherCalls();
        }
    }
}
