using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Models;

public class TypingTelemetryValidationTest
{
    private static bool IsValid(object input) => Validator.TryValidateObject(input,
        new ValidationContext(input), new List<ValidationResult>(), true);

    private static TypingSessionContextCreateRequest Session() => new()
    {
        UserResultId = 1, LayoutId = 1, TextSnapshot = "ї😀",
        StartedAt = new DateTime(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc),
        CompletedAt = new DateTime(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc)
    };

    [Theory]
    [InlineData(null, null, false)]
    [InlineData(1, 1, false)]
    [InlineData(1, null, true)]
    [InlineData(null, 1, true)]
    [InlineData(0, null, false)]
    [InlineData(null, -1, false)]
    public void Session_RequiresExactlyOnePositiveResult(int? regular, int? adaptive, bool valid)
    {
        var input = Session();
        input.UserResultId = regular;
        input.AdaptiveExerciseResultId = adaptive;
        Assert.Equal(valid, IsValid(input));
    }

    [Theory]
    [InlineData("layout")]
    [InlineData("text")]
    [InlineData("duration")]
    [InlineData("utcStart")]
    [InlineData("utcEnd")]
    [InlineData("precisionStart")]
    [InlineData("precisionEnd")]
    [InlineData("order")]
    public void Session_RejectsInvalidFields(string field)
    {
        var input = Session();
        switch (field)
        {
            case "layout": input.LayoutId = 0; break;
            case "text": input.TextSnapshot = null!; break;
            case "duration": input.DurationMs = -1; break;
            case "utcStart": input.StartedAt = DateTime.SpecifyKind(input.StartedAt, DateTimeKind.Unspecified); break;
            case "utcEnd": input.CompletedAt = DateTime.SpecifyKind(input.CompletedAt, DateTimeKind.Local); break;
            case "precisionStart": input.StartedAt = input.StartedAt.AddTicks(1); break;
            case "precisionEnd": input.CompletedAt = input.CompletedAt.AddTicks(1); break;
            case "order": input.CompletedAt = input.StartedAt.AddMilliseconds(-1); break;
        }
        Assert.False(IsValid(input));
    }

    [Fact]
    public void Session_DoesNotAddTextOrDurationBusinessRules()
    {
        var input = Session();
        input.TextSnapshot = "";
        input.DurationMs = long.MaxValue;
        Assert.True(IsValid(input));
    }

    [Fact]
    public void Batch_PreservesMultipleMistakesAtTheSamePosition()
    {
        var batch = new TypingEventsInsertRequest { Events = new()
        {
            new() { SequenceNumber = 0, Position = 0, ExpectedCharacter = "п", ActualCharacter = "п", ElapsedMs = 100 },
            new() { SequenceNumber = 1, Position = 1, ExpectedCharacter = "р", ActualCharacter = "и", ElapsedMs = 200 },
            new() { SequenceNumber = 2, Position = 1, ExpectedCharacter = "р", ActualCharacter = "т", ElapsedMs = 300 },
            new() { SequenceNumber = 3, Position = 1, ExpectedCharacter = "р", ActualCharacter = "р", ElapsedMs = 400 },
            new() { SequenceNumber = 4, Position = 2, ExpectedCharacter = "и", ActualCharacter = "и", ElapsedMs = 500 }
        } };

        Assert.True(IsValid(batch));
        var restored = JsonSerializer.Deserialize<TypingEventsInsertRequest>(JsonSerializer.Serialize(batch))!;
        Assert.Equal(new[] { 0, 1, 1, 1, 2 }, restored.Events.Select(e => e.Position));
        Assert.Equal(new[] { "п", "и", "т", "р", "и" }, restored.Events.Select(e => e.ActualCharacter));
        Assert.Equal(5, restored.Events.Select(e => e.SequenceNumber).Distinct().Count());
    }

    [Theory]
    [InlineData("null")]
    [InlineData("empty")]
    [InlineData("nullItem")]
    [InlineData("duplicate")]
    [InlineData("sequence")]
    [InlineData("position")]
    [InlineData("elapsed")]
    [InlineData("type")]
    [InlineData("key")]
    public void Batch_RejectsInvalidEvents(string field)
    {
        var item = new TypingEventCreateRequest();
        var input = new TypingEventsInsertRequest { Events = new() { item } };
        switch (field)
        {
            case "null": input.Events = null!; break;
            case "empty": input.Events.Clear(); break;
            case "nullItem": input.Events.Add(null!); break;
            case "duplicate": input.Events.Add(new()); break;
            case "sequence": item.SequenceNumber = -1; break;
            case "position": item.Position = -1; break;
            case "elapsed": item.ElapsedMs = -1; break;
            case "type": item.EventType = 3; break;
            case "key": item.KeyCode = new string('ї', 101); break;
        }
        Assert.False(IsValid(input));
    }

    [Fact]
    public void Batch_JsonRoundTripPreservesUnicodeNullsAndOrder()
    {
        var input = new TypingEventsInsertRequest { Events = new()
        {
            new() { SequenceNumber = 2, Position = 1, EventType = 2, ElapsedMs = long.MaxValue,
                ExpectedCharacter = "ї😀e\u0301", ActualCharacter = null, KeyCode = new string('ї', 100) },
            new() { SequenceNumber = 0, Position = 0, EventType = 0, ElapsedMs = 0 }
        } };
        Assert.True(IsValid(input));
        var result = JsonSerializer.Deserialize<TypingEventsInsertRequest>(JsonSerializer.Serialize(input))!;
        Assert.Equal(new[] { 2, 0 }, result.Events.Select(e => e.SequenceNumber));
        Assert.Equal("ї😀e\u0301", result.Events[0].ExpectedCharacter);
        Assert.Null(result.Events[0].ActualCharacter);
        Assert.Equal(long.MaxValue, result.Events[0].ElapsedMs);
        Assert.True(IsValid(result));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"SequenceNumber\":0,\"Position\":0,\"ElapsedMs\":0}")]
    [InlineData("{\"SequenceNumber\":0,\"Position\":0,\"ElapsedMs\":0,\"EventType\":0,\"UserId\":\"other\"}")]
    public void EventJson_RejectsMissingFieldsAndUserId(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TypingEventCreateRequest>(json));
    }

    [Fact]
    public void RequestContracts_ExcludeGeneratedIdsAndUserId()
    {
        foreach (var type in new[] { typeof(TypingSessionContextCreateRequest), typeof(TypingEventCreateRequest),
            typeof(TypingEventsInsertRequest), typeof(TypingSessionDetailRequest) })
        {
            Assert.Null(type.GetProperty("UserId"));
            Assert.Null(type.GetProperty("Id"));
        }
        Assert.Null(typeof(TypingEventCreateRequest).GetProperty("TypingSessionContextId"));
        Assert.False(IsValid(new TypingSessionDetailRequest { SessionId = 0 }));
        Assert.True(IsValid(new TypingSessionDetailRequest { SessionId = 1 }));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TypingSessionContextCreateRequest>("{}"));
    }

    [Theory]
    [InlineData(10, 20, true)]
    [InlineData(10, 10, true)]
    [InlineData(20, 10, false)]
    public void Batch_ElapsedTimeFollowsSequenceRatherThanArrayOrder(long firstElapsed, long secondElapsed, bool valid)
    {
        var batch = new TypingEventsInsertRequest { Events = new()
        {
            new() { SequenceNumber = 7, ElapsedMs = secondElapsed },
            new() { SequenceNumber = 0, ElapsedMs = firstElapsed }
        } };
        Assert.Equal(valid, IsValid(batch));
    }
}
