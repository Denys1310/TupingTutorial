using System.Data;

namespace TouchTupingTrainerBackend.Tests.Repositories;

public class RegularTypingTelemetryBatchTest
{
    private static DataTable Table()
    {
        var table = new DataTable();
        foreach (var column in new[] { ("SessionId", typeof(int)), ("UserResultId", typeof(int)),
            ("LayoutId", typeof(int)), ("StartedAt", typeof(DateTime)), ("CompletedAt", typeof(DateTime)),
            ("DurationMs", typeof(long)), ("TextSnapshot", typeof(string)), ("ResultType", typeof(byte)),
            ("Id", typeof(long)), ("TypingSessionContextId", typeof(int)), ("SequenceNumber", typeof(int)),
            ("Position", typeof(int)), ("ExpectedCharacter", typeof(string)), ("ActualCharacter", typeof(string)),
            ("EventType", typeof(byte)), ("ElapsedMs", typeof(long)), ("KeyCode", typeof(string)) })
            table.Columns.Add(column.Item1, column.Item2);
        return table;
    }

    private static void Add(DataTable table, int sessionId, byte resultType, int sequence, int position, string actual)
    {
        var start = new DateTime(2026, 11, 6);
        table.Rows.Add(sessionId, sessionId + 100, 2, start, start.AddSeconds(1), 1000L, "при", resultType,
            (long)(sessionId * 100 + sequence), sessionId, sequence, position, "р", actual, (byte)0,
            (long)(sequence * 100), DBNull.Value);
    }

    [Fact]
    public async Task MapsCompleteSessionsAndForwardsScopeAndCursorInOneCall()
    {
        var table = Table();
        Add(table, 8, 0, 0, 1, "и");
        Add(table, 8, 0, 1, 1, "т");
        Add(table, 8, 0, 2, 1, "р");
        Add(table, 12, 1, 0, 0, "п");
        var reader = table.CreateDataReader();
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectRegularTypingTelemetryBatch", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p).ReturnsAsync(reader);

        var batch = await new TypingTelemetryRepository(helper.Object)
            .GetRegularTypingTelemetryBatchAsync("user-a", 2, 7, 2);

        Assert.Equal(2, batch.ReturnedSessionCount);
        Assert.True(batch.MayHaveMore);
        Assert.Equal(12, batch.NextAfterSessionId);
        Assert.Equal(new byte[] { 0, 1 }, batch.Sessions.Select(s => s.ResultType));
        var session = batch.Sessions[0];
        Assert.Equal(108, session.Session.UserResultId);
        Assert.Null(session.Session.AdaptiveExerciseResultId);
        Assert.Equal(2, session.Session.LayoutId);
        Assert.Equal("при", session.Session.TextSnapshot);
        Assert.Equal(1000L, session.Session.DurationMs);
        Assert.Equal(new DateTime(2026, 11, 6), session.Session.StartedAt);
        Assert.Equal(session.Session.StartedAt.AddSeconds(1), session.Session.CompletedAt);
        Assert.Equal(new[] { 0, 1, 2 }, session.Events.Select(e => e.SequenceNumber));
        Assert.Equal(new[] { 1, 1, 1 }, session.Events.Select(e => e.Position));
        Assert.Equal(new[] { "и", "т", "р" }, session.Events.Select(e => e.ActualCharacter));
        Assert.All(session.Events, e => Assert.Null(e.KeyCode));
        Assert.Equal(4, captured.Length);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, "user-a", 450);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, 2);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@AfterSessionId", SqlDbType.Int, 7);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@BatchSize", SqlDbType.Int, 2);
        Assert.True(reader.IsClosed);
        helper.Verify(h => h.ExecuteReaderAsync(It.IsAny<string>(), It.IsAny<SqlParameter[]>()), Times.Once);
    }

    [Fact]
    public async Task SuccessivePagesRetainAllEventsAndEmptyPageRetainsCursor()
    {
        var first = Table();
        var second = Table();
        for (var i = 0; i < 7; i++) Add(first, 8, 0, i, 1, "р");
        Add(second, 12, 1, 0, 0, "п");
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.SetupSequence(h => h.ExecuteReaderAsync("dbo.SelectRegularTypingTelemetryBatch", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(first.CreateDataReader()).ReturnsAsync(second.CreateDataReader()).ReturnsAsync(Table().CreateDataReader());
        var repo = new TypingTelemetryRepository(helper.Object);
        var page1 = await repo.GetRegularTypingTelemetryBatchAsync("user-a", 2, batchSize: 1);
        var page2 = await repo.GetRegularTypingTelemetryBatchAsync("user-a", 2, page1.NextAfterSessionId, 1);
        var page3 = await repo.GetRegularTypingTelemetryBatchAsync("user-a", 2, page2.NextAfterSessionId, 1);
        Assert.Equal(7, Assert.Single(page1.Sessions).Events.Count);
        Assert.Single(Assert.Single(page2.Sessions).Events);
        Assert.Empty(page3.Sessions);
        Assert.Equal(0, page3.ReturnedSessionCount);
        Assert.Equal(12, page3.NextAfterSessionId);
        Assert.False(page3.MayHaveMore);
    }

    [Theory]
    [InlineData(0, 0, 100)]
    [InlineData(-1, 0, 100)]
    [InlineData(1, -1, 100)]
    [InlineData(1, 0, 0)]
    [InlineData(1, 0, 1001)]
    public async Task RejectsInvalidPaginationBeforeDatabaseAccess(int layout, int cursor, int size)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new TypingTelemetryRepository(helper.Object)
            .GetRegularTypingTelemetryBatchAsync("user-a", layout, cursor, size));
        helper.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RejectsMissingUser(string? user)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => new TypingTelemetryRepository(helper.Object)
            .GetRegularTypingTelemetryBatchAsync(user!, 1));
        helper.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CancelledRequestDoesNotOpenReader()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new TypingTelemetryRepository(helper.Object)
            .GetRegularTypingTelemetryBatchAsync("user-a", 1, cancellationToken: new CancellationToken(true)));
        helper.VerifyNoOtherCalls();
    }
}
