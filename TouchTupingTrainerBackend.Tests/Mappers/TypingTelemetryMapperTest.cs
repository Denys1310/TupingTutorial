using System.Data;

namespace TouchTupingTrainerBackend.Tests.Mappers;

public class TypingTelemetryMapperTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Session_MapsBothResultSourcesAndPreservesStoredValues(bool adaptive)
    {
        var table = new DataTable();
        table.Columns.Add("TextSnapshot", typeof(string));
        table.Columns.Add("DurationMs", typeof(long));
        table.Columns.Add("CompletedAt", typeof(DateTime));
        table.Columns.Add("StartedAt", typeof(DateTime));
        table.Columns.Add("LayoutId", typeof(int));
        table.Columns.Add("AdaptiveExerciseResultId", typeof(int));
        table.Columns.Add("UserResultId", typeof(int));
        table.Columns.Add("Id", typeof(int));
        var start = new DateTime(2026, 11, 6, 12, 0, 0, 123);
        var end = start.AddMilliseconds(456);
        table.Rows.Add("ї😀e\u0301", long.MaxValue, end, start, 3,
            adaptive ? 42 : DBNull.Value, adaptive ? DBNull.Value : 41, 7);
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        var result = TypingSessionContextMapper.Map(reader);

        Assert.Equal(7, result.Id);
        Assert.Equal(adaptive ? null : (int?)41, result.UserResultId);
        Assert.Equal(adaptive ? (int?)42 : null, result.AdaptiveExerciseResultId);
        Assert.Equal(3, result.LayoutId);
        Assert.Equal(start, result.StartedAt);
        Assert.Equal(start.Kind, result.StartedAt.Kind);
        Assert.Equal(end, result.CompletedAt);
        Assert.Equal(long.MaxValue, result.DurationMs);
        Assert.Equal("ї😀e\u0301", result.TextSnapshot);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("ї😀", "e\u0301", "KeyЇ")]
    [InlineData("", "", "")]
    public void Event_MapsNullableUnicodeAndNumericValues(string? expected, string? actual, string? key)
    {
        var table = new DataTable();
        table.Columns.Add("KeyCode", typeof(string));
        table.Columns.Add("ElapsedMs", typeof(long));
        table.Columns.Add("EventType", typeof(byte));
        table.Columns.Add("ActualCharacter", typeof(string));
        table.Columns.Add("ExpectedCharacter", typeof(string));
        table.Columns.Add("Position", typeof(int));
        table.Columns.Add("SequenceNumber", typeof(int));
        table.Columns.Add("TypingSessionContextId", typeof(int));
        table.Columns.Add("Id", typeof(long));
        table.Rows.Add((object?)key ?? DBNull.Value, long.MaxValue, (byte)2,
            (object?)actual ?? DBNull.Value, (object?)expected ?? DBNull.Value,
            int.MaxValue, 0, 7, long.MaxValue);
        using var reader = table.CreateDataReader();
        Assert.True(reader.Read());

        var result = TypingEventMapper.Map(reader);

        Assert.Equal(long.MaxValue, result.Id);
        Assert.Equal(7, result.TypingSessionContextId);
        Assert.Equal(0, result.SequenceNumber);
        Assert.Equal(int.MaxValue, result.Position);
        Assert.Equal(expected, result.ExpectedCharacter);
        Assert.Equal(actual, result.ActualCharacter);
        Assert.Equal((byte)2, result.EventType);
        Assert.Equal(long.MaxValue, result.ElapsedMs);
        Assert.Equal(key, result.KeyCode);
    }
}
