using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories
{
    public class AdaptiveExerciseResultRepositoryTest
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task GetAdaptiveExerciseResultsAsync_ShouldExecuteContractAndReturnResults(bool hasRows, bool useFilters)
        {
            const string userId = "user-42";
            int? adaptiveExerciseId = useFilters ? 17 : null;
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
            var reader = AdaptiveRepositoryTestHelper.CreateReader(hasRows ? 2 : 0,
                ("Id", typeof(int), expected.Id),
                ("AdaptiveExerciseId", typeof(int), expected.AdaptiveExerciseId),
                ("UserId", typeof(string), expected.UserId),
                ("Accuracy", typeof(decimal), expected.Accuracy),
                ("Speed", typeof(decimal), expected.Speed),
                ("StartedAt", typeof(DateTime), expected.StartedAt),
                ("CompletedAt", typeof(DateTime), expected.CompletedAt));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseResults", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseResultRepository(helper.Object);

            var result = await repo.GetAdaptiveExerciseResultsAsync(userId, adaptiveExerciseId);

            Assert.Equal(hasRows ? 2 : 0, result.Count);
            foreach (var item in result)
            {
                item.Should().BeEquivalentTo(expected);
            }
            Assert.Equal(2, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@AdaptiveExerciseId", SqlDbType.Int, (object?)adaptiveExerciseId ?? DBNull.Value);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseResults", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task GetAdaptiveExerciseResultsAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new AdaptiveExerciseResultRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.GetAdaptiveExerciseResultsAsync(userId!, null));

            helper.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task InsertAdaptiveExerciseResultAsync_ShouldExecuteContractAndReturnResults()
        {
            const string userId = "user-42";
            var result = new AdaptiveExerciseResult
            {
                Id = 18,
                AdaptiveExerciseId = 17,
                UserId = "user-42",
                Accuracy = 98.75m,
                Speed = 12345678.91m,
                StartedAt = new DateTime(2026, 11, 6, 12, 34, 56, 123, DateTimeKind.Unspecified),
                CompletedAt = new DateTime(2026, 11, 6, 12, 35, 57, 456, DateTimeKind.Unspecified)
            };
            var reader = AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 678));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            SqlParameter[] captured = null!;
            helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExerciseResult", It.IsAny<SqlParameter[]>()))
                .Callback<string, SqlParameter[]>((_, parameters) => captured = parameters)
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseResultRepository(helper.Object);

            var generatedId = await repo.InsertAdaptiveExerciseResultAsync(userId, result);

            Assert.Equal(678, generatedId);
            Assert.Equal(6, captured.Length);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@AdaptiveExerciseId", SqlDbType.Int, result.AdaptiveExerciseId);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, userId, size: 450);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@Accuracy", SqlDbType.Decimal, result.Accuracy, precision: 5, scale: 2);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@Speed", SqlDbType.Decimal, result.Speed, precision: 10, scale: 2);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@StartedAt", SqlDbType.DateTime2, result.StartedAt, scale: 3);
            AdaptiveRepositoryTestHelper.AssertParameter(captured, "@CompletedAt", SqlDbType.DateTime2, result.CompletedAt, scale: 3);
            Assert.True(reader.IsClosed);
            helper.Verify(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExerciseResult", It.IsAny<SqlParameter[]>()), Times.Once);
            helper.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task InsertAdaptiveExerciseResultAsync_WhenNoIdReturned_ShouldThrowAndDisposeReader()
        {
            var reader = AdaptiveRepositoryTestHelper.CreateReader(0, ("Id", typeof(int), 678));
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertAdaptiveExerciseResult", It.IsAny<SqlParameter[]>()))
                .ReturnsAsync(reader);
            var repo = new AdaptiveExerciseResultRepository(helper.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repo.InsertAdaptiveExerciseResultAsync("user-42", new AdaptiveExerciseResult()));

            Assert.True(reader.IsClosed);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public async Task InsertAdaptiveExerciseResultAsync_WithoutUserId_ShouldRejectBeforeDatabaseAccess(string? userId)
        {
            var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
            var repo = new AdaptiveExerciseResultRepository(helper.Object);

            await Assert.ThrowsAnyAsync<ArgumentException>(() => repo.InsertAdaptiveExerciseResultAsync(userId!, new AdaptiveExerciseResult()));

            helper.VerifyNoOtherCalls();
        }
    }
}
