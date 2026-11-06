using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories
{
    public class AdaptiveExerciseRepositoryTest
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetAdaptiveExercisesAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? layoutId = useFilters ? 3 : null;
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
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("StudySet", typeof(string), expected.StudySet),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("Strategy", typeof(string), expected.Strategy),
                ("StrategyVersion", typeof(string), expected.StrategyVersion),
                ("TargetCharacters", typeof(string), expected.TargetCharacters),
                ("TargetCombinations", typeof(string), expected.TargetCombinations),
                ("GenerationParameters", typeof(string), expected.GenerationParameters),
                ("CreatedAt", typeof(DateTime), expected.CreatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExercises", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            var result = await repo.GetAdaptiveExercisesAsync(userId, layoutId);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(2, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, (object?)layoutId ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExercises", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetAdaptiveExercisesAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetAdaptiveExercisesAsync(userId!, null));

            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task GetAdaptiveExerciseByIdAsync_ShouldExecuteContractAndReturnResults(bool hasRows)
        {
            const string userId = "user-42";
            const int id = 17;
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
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 1 : 0,
                ("Id", typeof(int), expected.Id),
                ("StudySet", typeof(string), expected.StudySet),
                ("UserId", typeof(string), expected.UserId),
                ("LayoutId", typeof(int), expected.LayoutId),
                ("Strategy", typeof(string), expected.Strategy),
                ("StrategyVersion", typeof(string), expected.StrategyVersion),
                ("TargetCharacters", typeof(string), expected.TargetCharacters),
                ("TargetCombinations", typeof(string), expected.TargetCombinations),
                ("GenerationParameters", typeof(string), expected.GenerationParameters),
                ("CreatedAt", typeof(DateTime), expected.CreatedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseById", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            var result = await repo.GetAdaptiveExerciseByIdAsync(userId, id);

            if (hasRows)
            {
                result.Should().BeEquivalentTo(expected);
            }
            else
            {
                Assert.Null(result);
            }
            Assert.Equal(2, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@Id", SqlDbType.Int, id);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseById", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetAdaptiveExerciseByIdAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetAdaptiveExerciseByIdAsync(userId!, 17));

            helper.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task InsertAdaptiveExerciseAsync_ShouldExecuteContractAndReturnResults()
        {
            const string userId = "user-42";
            var exercise = new AdaptiveExercise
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
            var reader = AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 678));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExercise", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            var result = await repo.InsertAdaptiveExerciseAsync(userId, exercise);

            Assert.Equal(678, result);
            Assert.Equal(8, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, exercise.LayoutId);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@StudySet", SqlDbType.NVarChar, exercise.StudySet, size: -1);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@Strategy", SqlDbType.NVarChar, exercise.Strategy, size: 50);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@StrategyVersion", SqlDbType.NVarChar, exercise.StrategyVersion, size: 30);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@TargetCharacters", SqlDbType.NVarChar, exercise.TargetCharacters, size: -1);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@TargetCombinations", SqlDbType.NVarChar, exercise.TargetCombinations, size: -1);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@GenerationParameters", SqlDbType.NVarChar, exercise.GenerationParameters, size: -1);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExercise", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task InsertAdaptiveExerciseAsync_WhenNoIdReturned_ShouldThrowAndDisposeReader()
        {
            var reader = AdaptiveRepositoryTestHelper.CreateReader(0, ("Id", typeof(int), 678));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExercise", It.IsAny<SqlParameter[]>()))
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repo.InsertAdaptiveExerciseAsync("user-42", new AdaptiveExercise()));

            Assert.True(reader.IsClosed);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task InsertAdaptiveExerciseAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new AdaptiveExerciseRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.InsertAdaptiveExerciseAsync(userId!, new AdaptiveExercise()));

            helper.VerifyNoOtherCalls();
        }
    }
}
