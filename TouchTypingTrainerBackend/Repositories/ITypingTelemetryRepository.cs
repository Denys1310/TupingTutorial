using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories;

/// <summary>User-scoped raw telemetry persistence.</summary>
public interface ITypingTelemetryRepository
{
    Task<int> InsertTypingSessionContextAsync(string userId, TypingSessionContextCreateRequest session);
    Task<int> InsertTypingEventsAsync(string userId, int sessionId, IReadOnlyCollection<TypingEventCreateRequest> events);
    Task<TypingSessionContext?> GetTypingSessionContextByIdAsync(string userId, int sessionId);
    Task<List<TypingEvent>> GetTypingEventsBySessionIdAsync(string userId, int sessionId);
    Task<RegularTypingTelemetryBatch> GetRegularTypingTelemetryBatchAsync(string userId, int layoutId,
        int afterSessionId = 0, int batchSize = 100, CancellationToken cancellationToken = default);
}
