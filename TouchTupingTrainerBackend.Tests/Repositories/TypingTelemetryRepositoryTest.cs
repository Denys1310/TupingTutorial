using System.Data;
using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Repositories;

public class TypingTelemetryRepositoryTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_UsesExactParametersAndGeneratedIntId(bool adaptive)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertTypingSessionContext", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p)
            .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(1, ("Id", typeof(int), 42)));
        var session = new TypingSessionContextCreateRequest
        {
            UserResultId = adaptive ? null : 3, AdaptiveExerciseResultId = adaptive ? 4 : null,
            LayoutId = 2, StartedAt = DateTime.UtcNow, CompletedAt = DateTime.UtcNow,
            DurationMs = long.MaxValue, TextSnapshot = "ї😀e\u0301"
        };

        Assert.Equal(42, await new TypingTelemetryRepository(helper.Object).InsertTypingSessionContextAsync("user-a", session));

        Assert.Equal(8, captured.Length);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, "user-a", 450);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@LayoutId", SqlDbType.Int, 2);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@StartedAt", SqlDbType.DateTime2, session.StartedAt, scale: 3);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@CompletedAt", SqlDbType.DateTime2, session.CompletedAt, scale: 3);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@DurationMs", SqlDbType.BigInt, long.MaxValue);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@TextSnapshot", SqlDbType.NVarChar, session.TextSnapshot, -1);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserResultId", SqlDbType.Int, (object?)session.UserResultId ?? DBNull.Value);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@AdaptiveExerciseResultId", SqlDbType.Int, (object?)session.AdaptiveExerciseResultId ?? DBNull.Value);
        helper.VerifyAll();
    }

    [Fact]
    public async Task Batch_UsesPascalCaseArrayWithExplicitNullsAndReturnsInsertedCount()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        helper.Setup(h => h.ExecuteReaderAsync("dbo.InsertTypingEvents", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p)
            .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(1, ("InsertedCount", typeof(int), 1)));
        var events = new[] { new TypingEventCreateRequest
        {
            SequenceNumber = 7, Position = 2, ExpectedCharacter = "ї😀e\u0301", ActualCharacter = null,
            EventType = 2, ElapsedMs = long.MaxValue, KeyCode = null
        } };
        Assert.Equal(1, await new TypingTelemetryRepository(helper.Object).InsertTypingEventsAsync("user-b", 9, events));
        Assert.Equal(3, captured.Length);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, "user-b", 450);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@TypingSessionContextId", SqlDbType.Int, 9);
        var jsonParameter = Assert.Single(captured, p => p.ParameterName == "@EventsJson");
        Assert.Equal(SqlDbType.NVarChar, jsonParameter.SqlDbType);
        Assert.Equal(-1, jsonParameter.Size);
        using var json = JsonDocument.Parse((string)jsonParameter.Value);
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        var row = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal(new[] { "SequenceNumber", "Position", "ExpectedCharacter", "ActualCharacter", "EventType", "ElapsedMs", "KeyCode" },
            row.EnumerateObject().Select(p => p.Name));
        Assert.Equal(7, row.GetProperty("SequenceNumber").GetInt32());
        Assert.Equal(2, row.GetProperty("Position").GetInt32());
        Assert.Equal("ї😀e\u0301", row.GetProperty("ExpectedCharacter").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("ActualCharacter").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("KeyCode").ValueKind);
        Assert.Equal(2, row.GetProperty("EventType").GetByte());
        Assert.Equal(long.MaxValue, row.GetProperty("ElapsedMs").GetInt64());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Insert_RejectsMissingReturnRow(bool session)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.Setup(h => h.ExecuteReaderAsync(session ? "dbo.InsertTypingSessionContext" : "dbo.InsertTypingEvents", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(0, (session ? "Id" : "InsertedCount", typeof(int), 0)));
        var repo = new TypingTelemetryRepository(helper.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session
            ? repo.InsertTypingSessionContextAsync("user-a", new() { TextSnapshot = "" })
            : repo.InsertTypingEventsAsync("user-a", 1, new[] { new TypingEventCreateRequest() }));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Select_UsesUserScopedContractsAndHandlesAbsentRows(bool session)
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        SqlParameter[] captured = null!;
        helper.Setup(h => h.ExecuteReaderAsync(session ? "dbo.SelectTypingSessionContextById" : "dbo.SelectTypingEventsBySessionId", It.IsAny<SqlParameter[]>()))
            .Callback<string, SqlParameter[]>((_, p) => captured = p)
            .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(0));
        var repo = new TypingTelemetryRepository(helper.Object);
        if (session) Assert.Null(await repo.GetTypingSessionContextByIdAsync("user-b", 8));
        else Assert.Empty(await repo.GetTypingEventsBySessionIdAsync("user-b", 8));
        Assert.Equal(2, captured.Length);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, "@UserId", SqlDbType.NVarChar, "user-b", 450);
        AdaptiveRepositoryTestHelper.AssertParameter(captured, session ? "@Id" : "@TypingSessionContextId", SqlDbType.Int, 8);
    }

    [Fact]
    public async Task SelectSession_MapsReturnedRow()
    {
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        var start = new DateTime(2026, 11, 6);
        helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectTypingSessionContextById", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(AdaptiveRepositoryTestHelper.CreateReader(1,
                ("Id", typeof(int), 8), ("UserResultId", typeof(int), DBNull.Value),
                ("AdaptiveExerciseResultId", typeof(int), 2), ("LayoutId", typeof(int), 1),
                ("StartedAt", typeof(DateTime), start), ("CompletedAt", typeof(DateTime), start),
                ("DurationMs", typeof(long), 0L), ("TextSnapshot", typeof(string), "ї😀")));
        var result = await new TypingTelemetryRepository(helper.Object).GetTypingSessionContextByIdAsync("user-a", 8);
        Assert.Equal(8, result!.Id);
        Assert.Null(result.UserResultId);
        Assert.Equal(2, result.AdaptiveExerciseResultId);
        Assert.Equal("ї😀", result.TextSnapshot);
    }

    [Fact]
    public async Task SelectEvents_PreservesProcedureSequenceOrder()
    {
        var table = new DataTable();
        foreach (var column in new[] { ("Id", typeof(long)), ("TypingSessionContextId", typeof(int)),
            ("SequenceNumber", typeof(int)), ("Position", typeof(int)), ("ExpectedCharacter", typeof(string)),
            ("ActualCharacter", typeof(string)), ("EventType", typeof(byte)), ("ElapsedMs", typeof(long)), ("KeyCode", typeof(string)) })
            table.Columns.Add(column.Item1, column.Item2);
        table.Rows.Add(20L, 8, 0, 0, "ї", DBNull.Value, (byte)0, 0L, DBNull.Value);
        table.Rows.Add(10L, 8, 2, 1, DBNull.Value, "😀", (byte)1, 10L, "Backspace");
        var helper = new Mock<ISprocHelper>(MockBehavior.Strict);
        helper.Setup(h => h.ExecuteReaderAsync("dbo.SelectTypingEventsBySessionId", It.IsAny<SqlParameter[]>()))
            .ReturnsAsync(table.CreateDataReader());
        var events = await new TypingTelemetryRepository(helper.Object).GetTypingEventsBySessionIdAsync("user-a", 8);
        Assert.Equal(new[] { 0, 2 }, events.Select(e => e.SequenceNumber));
        Assert.Equal("😀", events[1].ActualCharacter);
        Assert.Null(events[0].ActualCharacter);
    }
}
