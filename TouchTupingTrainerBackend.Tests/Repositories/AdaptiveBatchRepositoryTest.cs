using System.Text.Json;
using TouchTupingTrainerBackend.Tests.Integration;

namespace TouchTupingTrainerBackend.Tests.Repositories;

public sealed class AdaptiveBatchRepositoryTest
{
    [Fact]
    public async Task CutoffUsesFirstExerciseOfLatestScopedBatchAndPassesCancellation()
    {
        using var f = new AdaptiveBatchScenario();
        Assert.Null(await f.Batches.GetLatestCreatedAtAsync("owner", 2));
        var batch = await f.Service.GenerateAsync("owner", 2);
        var time = new DateTime(2026, 11, 14, 12, 0, 0);
        foreach (System.Data.DataRow row in f.Saved[batch.BatchId].Rows) row["CreatedAt"] = time.AddSeconds(1);
        f.Saved[batch.BatchId].Rows[0]["CreatedAt"] = time;
        using var cancellation = new CancellationTokenSource();
        Assert.Equal(time, await f.Batches.GetLatestCreatedAtAsync("owner", 2, cancellation.Token));
        Assert.Equal(cancellation.Token, f.LastSqlToken);
        Assert.Null(await f.Batches.GetLatestCreatedAtAsync("other", 2));
        Assert.Null(await f.Batches.GetLatestCreatedAtAsync("owner", 3));
    }

    private static BatchGenerationRequest Request() => BatchGenerationRequestMapper.Map(new(2, "en", "1",
        [new("a", .1, 10, 1, [])], [new("ab", .1, 10, 1, [])],
        Enum.GetValues<AdaptationExerciseType>().Select((t, i) => new AdaptationExerciseSpecification(i + 1, t)).ToArray()),
        ["a", "b", " ", "."]);

    [Fact]
    public async Task InsertPassesSharedMetadataToOneStoredProcedure()
    {
        using var f = new AdaptiveBatchScenario();
        var batch = await f.Service.GenerateAsync("owner", 2);
        Assert.All(f.Saved[batch.BatchId].Rows.Cast<System.Data.DataRow>(), r => Assert.Equal(batch.BatchId, r["BatchId"]));
        f.Sql.Verify(s => s.ExecuteReaderAsync("dbo.InsertAdaptiveExerciseBatch", It.Is<SqlParameter[]>(p =>
            p.Single(v => v.ParameterName == "@UserId").Size == 450 &&
            p.Single(v => v.ParameterName == "@BatchId").SqlDbType == System.Data.SqlDbType.UniqueIdentifier),
            It.IsAny<CancellationToken>()), Times.Once);
        var first = batch.Exercises[0].Exercise;
        Assert.Equal("DeterministicAdaptation", first.Strategy); Assert.Equal("1", first.StrategyVersion);
        Assert.Equal("a", JsonSerializer.Deserialize<string[]>(first.TargetCharacters)![0]);
        Assert.Equal(40, JsonDocument.Parse(first.GenerationParameters).RootElement.GetProperty("Length").GetProperty("Minimum").GetInt32());
    }

    [Fact]
    public async Task InvalidBatchIsRejectedBeforeSql()
    {
        var sql = new Mock<ISprocHelper>(MockBehavior.Strict);
        var repository = new AdaptiveBatchRepository(sql.Object, new BatchGenerationValidator());
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => repository.InsertAsync("owner", Guid.NewGuid(), Request(), new("1", [])));
        Assert.Equal(AdaptiveGenerationFailure.InvalidGeneratedBatch, error.Failure); sql.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DuplicateIdentifierCannotOverwriteExistingFakePersistence()
    {
        using var f = new AdaptiveBatchScenario();
        var batch = await f.Service.GenerateAsync("owner", 2);
        var response = new BatchGenerationResponse("1", batch.Exercises.Select(e => new GeneratedBatchExercise(e.Order, e.Type, e.Exercise.StudySet)).ToArray());
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Batches.InsertAsync("owner", batch.BatchId, Request(), response));
        Assert.Equal(AdaptiveGenerationFailure.DuplicateBatch, error.Failure); Assert.Single(f.Saved);
        Assert.Equal(1, f.Http.Calls);
    }

    [Fact]
    public async Task PartialStoredResultIsRejected()
    {
        using var f = new AdaptiveBatchScenario(); var batch = await f.Service.GenerateAsync("owner", 2);
        f.Saved[batch.BatchId].Rows.RemoveAt(0);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Batches.GetAsync("owner", batch.BatchId));
    }

    [Fact]
    public async Task WrongScopeStoredResultIsRejectedAndReaderDisposed()
    {
        using var f = new AdaptiveBatchScenario(); var batch = await f.Service.GenerateAsync("owner", 2);
        using var reader = f.Saved[batch.BatchId].CreateDataReader();
        f.Sql.Setup(s => s.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseBatch", It.IsAny<SqlParameter[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reader);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Batches.GetAsync("other", batch.BatchId));
        Assert.True(reader.IsClosed);
    }

    [Fact]
    public async Task PreCancelledRetrievalDoesNotInvokeSql()
    {
        var sql = new Mock<ISprocHelper>(MockBehavior.Strict);
        var repository = new AdaptiveBatchRepository(sql.Object, new BatchGenerationValidator());
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => repository.GetAsync("owner", Guid.NewGuid(), cancellation.Token));
        sql.VerifyNoOtherCalls();
    }
}
