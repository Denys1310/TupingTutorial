using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories;

/// <summary>Uses the user-scoped dbo telemetry procedures.</summary>
public class TypingTelemetryRepository(ISprocHelper _sh) : ITypingTelemetryRepository
{
    public async Task<int> InsertTypingSessionContextAsync(string userId, TypingSessionContextCreateRequest session)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(session);
        var parameters = new[]
        {
            UserParameter(userId),
            new SqlParameter("@LayoutId", SqlDbType.Int) { Value = session.LayoutId },
            new SqlParameter("@StartedAt", SqlDbType.DateTime2) { Value = session.StartedAt, Scale = 3 },
            new SqlParameter("@CompletedAt", SqlDbType.DateTime2) { Value = session.CompletedAt, Scale = 3 },
            new SqlParameter("@DurationMs", SqlDbType.BigInt) { Value = session.DurationMs },
            new SqlParameter("@TextSnapshot", SqlDbType.NVarChar, -1) { Value = session.TextSnapshot },
            new SqlParameter("@UserResultId", SqlDbType.Int) { Value = (object?)session.UserResultId ?? DBNull.Value },
            new SqlParameter("@AdaptiveExerciseResultId", SqlDbType.Int) { Value = (object?)session.AdaptiveExerciseResultId ?? DBNull.Value }
        };
        using var dr = await _sh.ExecuteReaderAsync("dbo.InsertTypingSessionContext", parameters);
        if (!await dr.ReadAsync())
            throw new InvalidOperationException("Session insertion did not return an Id.");
        return dr.GetInt32(dr.GetOrdinal("Id"));
    }

    public async Task<int> InsertTypingEventsAsync(string userId, int sessionId, IReadOnlyCollection<TypingEventCreateRequest> events)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(events);
        // Default serializer options retain PascalCase names and explicit nulls for OPENJSON.
        var parameters = new[]
        {
            new SqlParameter("@TypingSessionContextId", SqlDbType.Int) { Value = sessionId },
            UserParameter(userId),
            new SqlParameter("@EventsJson", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(events) }
        };
        using var dr = await _sh.ExecuteReaderAsync("dbo.InsertTypingEvents", parameters);
        if (!await dr.ReadAsync())
            throw new InvalidOperationException("Event insertion did not return InsertedCount.");
        return dr.GetInt32(dr.GetOrdinal("InsertedCount"));
    }

    public async Task<TypingSessionContext?> GetTypingSessionContextByIdAsync(string userId, int sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        using var dr = await _sh.ExecuteReaderAsync("dbo.SelectTypingSessionContextById", new[]
        {
            new SqlParameter("@Id", SqlDbType.Int) { Value = sessionId }, UserParameter(userId)
        });
        return await dr.ReadAsync() ? TypingSessionContextMapper.Map(dr) : null;
    }

    public async Task<List<TypingEvent>> GetTypingEventsBySessionIdAsync(string userId, int sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        using var dr = await _sh.ExecuteReaderAsync("dbo.SelectTypingEventsBySessionId", new[]
        {
            new SqlParameter("@TypingSessionContextId", SqlDbType.Int) { Value = sessionId }, UserParameter(userId)
        });
        var events = new List<TypingEvent>();
        while (await dr.ReadAsync())
            events.Add(TypingEventMapper.Map(dr));
        return events;
    }

    public async Task<RegularTypingTelemetryBatch> GetRegularTypingTelemetryBatchAsync(string userId, int layoutId,
        int afterSessionId = 0, int batchSize = 100, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
        if (afterSessionId < 0) throw new ArgumentOutOfRangeException(nameof(afterSessionId));
        if (batchSize is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(batchSize));
        cancellationToken.ThrowIfCancellationRequested();
        // ISprocHelper has no command cancellation parameter. Row reads can be cancelled.
        using var dr = await _sh.ExecuteReaderAsync("dbo.SelectRegularTypingTelemetryBatch", new[]
        {
            UserParameter(userId),
            new SqlParameter("@LayoutId", SqlDbType.Int) { Value = layoutId },
            new SqlParameter("@AfterSessionId", SqlDbType.Int) { Value = afterSessionId },
            new SqlParameter("@BatchSize", SqlDbType.Int) { Value = batchSize }
        });
        var sessions = new List<RegularTypingSessionTelemetry>();
        while (await dr.ReadAsync(cancellationToken))
        {
            var sessionId = dr.GetInt32(dr.GetOrdinal("SessionId"));
            if (sessions.Count == 0 || sessions[^1].Session.Id != sessionId)
            {
                sessions.Add(new RegularTypingSessionTelemetry
                {
                    ResultType = dr.GetByte(dr.GetOrdinal("ResultType")),
                    Session = new TypingSessionContext
                    {
                        Id = sessionId,
                        UserResultId = dr.GetInt32(dr.GetOrdinal("UserResultId")),
                        LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                        StartedAt = dr.GetDateTime(dr.GetOrdinal("StartedAt")),
                        CompletedAt = dr.GetDateTime(dr.GetOrdinal("CompletedAt")),
                        DurationMs = dr.GetInt64(dr.GetOrdinal("DurationMs")),
                        TextSnapshot = dr.GetString(dr.GetOrdinal("TextSnapshot"))
                    }
                });
            }
            sessions[^1].Events.Add(TypingEventMapper.Map(dr));
        }
        var batch = new RegularTypingTelemetryBatch
        {
            NextAfterSessionId = sessions.Count == 0 ? afterSessionId : sessions[^1].Session.Id,
            MayHaveMore = sessions.Count == batchSize
        };
        batch.Sessions.AddRange(sessions);
        return batch;
    }

    private static SqlParameter UserParameter(string userId) =>
        new("@UserId", SqlDbType.NVarChar, 450) { Value = userId };
}
