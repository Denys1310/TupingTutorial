using System.ComponentModel.DataAnnotations;

namespace TouchTupingTrainerBackend.Tests.MediatorHandlers;

public class TypingTelemetryHandlersTest
{
    internal static TypingSessionContextCreateRequest Session() => new()
    {
        UserResultId = 1, LayoutId = 1, TextSnapshot = "ї😀",
        StartedAt = new DateTime(2026, 11, 6, 0, 0, 0, DateTimeKind.Utc),
        CompletedAt = new DateTime(2026, 11, 6, 0, 0, 1, DateTimeKind.Utc), DurationMs = 1000
    };

    [Fact]
    public async Task Handlers_PropagateUserIdsArgumentsAndResults()
    {
        var repo = new Mock<ITypingTelemetryRepository>(MockBehavior.Strict);
        var session = Session();
        var batch = new TypingEventsInsertRequest { Events = new() { new() } };
        var row = new TypingSessionContext { Id = 42 };
        var events = new List<TypingEvent> { new() { SequenceNumber = 0 }, new() { SequenceNumber = 2 } };
        repo.Setup(r => r.InsertTypingSessionContextAsync("user-b", session)).ReturnsAsync(42);
        repo.Setup(r => r.InsertTypingEventsAsync("user-b", 42, batch.Events)).ReturnsAsync(1);
        repo.Setup(r => r.GetTypingSessionContextByIdAsync("user-b", 42)).ReturnsAsync(row);
        repo.Setup(r => r.GetTypingEventsBySessionIdAsync("user-b", 42)).ReturnsAsync(events);
        Assert.Equal(42, await new CreateTypingSessionContextHandler(repo.Object).Handle(new("user-b", session), default));
        Assert.Equal(1, await new InsertTypingEventsHandler(repo.Object).Handle(new("user-b", 42, batch), default));
        Assert.Same(row, await new GetTypingSessionContextByIdHandler(repo.Object).Handle(new("user-b", 42), default));
        Assert.Same(events, await new GetTypingEventsBySessionIdHandler(repo.Object).Handle(new("user-b", 42), default));
        repo.VerifyAll();
    }

    [Fact]
    public async Task InvalidInput_DoesNotCallRepository()
    {
        var repo = new Mock<ITypingTelemetryRepository>(MockBehavior.Strict);
        var session = Session();
        session.AdaptiveExerciseResultId = 2;
        await Assert.ThrowsAsync<ValidationException>(() => new CreateTypingSessionContextHandler(repo.Object).Handle(new("user-a", session), default));
        await Assert.ThrowsAsync<ValidationException>(() => new InsertTypingEventsHandler(repo.Object).Handle(
            new("user-a", 1, new() { Events = new() { new(), new() } }), default));
        await Assert.ThrowsAsync<ValidationException>(() => new InsertTypingEventsHandler(repo.Object).Handle(
            new("user-a", 0, new() { Events = new() { new() } }), default));
        repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MissingOrInaccessibleSessions_StayMissing()
    {
        var repo = new Mock<ITypingTelemetryRepository>(MockBehavior.Strict);
        repo.Setup(r => r.GetTypingSessionContextByIdAsync("other", 1)).ReturnsAsync((TypingSessionContext?)null);
        repo.Setup(r => r.GetTypingEventsBySessionIdAsync("other", 1)).ReturnsAsync(new List<TypingEvent>());
        Assert.Null(await new GetTypingSessionContextByIdHandler(repo.Object).Handle(new("other", 1), default));
        Assert.Empty(await new GetTypingEventsBySessionIdHandler(repo.Object).Handle(new("other", 1), default));
    }
}
