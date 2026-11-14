using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;

namespace TouchTypingTrainerBackend.Repositories;

public sealed class AdaptiveBatchRepository(ISprocHelper sql, IBatchGenerationValidator validator) : IAdaptiveBatchRepository
{
    public const string Strategy = "DeterministicAdaptation";

    public async Task<AdaptiveExerciseBatch> InsertAsync(string userId, Guid batchId, BatchGenerationRequest request,
        BatchGenerationResponse response, CancellationToken cancellationToken = default)
    {
        Scope(userId, batchId);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(response);
        cancellationToken.ThrowIfCancellationRequested();
        if (!validator.Validate(request, response).IsValid)
            throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InvalidGeneratedBatch);
        var exercises = response.Exercises.OrderBy(e => e.Order).Select(e => new { e.Order, Type = e.Type.ToString(), e.Text });
        try
        {
            using var reader = await sql.ExecuteReaderAsync("dbo.InsertAdaptiveExerciseBatch",
            [
                new("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new("@BatchId", SqlDbType.UniqueIdentifier) { Value = batchId },
                new("@LayoutId", SqlDbType.Int) { Value = request.LayoutId },
                new("@Strategy", SqlDbType.NVarChar, 50) { Value = Strategy },
                new("@StrategyVersion", SqlDbType.NVarChar, 30) { Value = "1" },
                new("@TargetCharacters", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(request.TargetCharacters) },
                new("@TargetCombinations", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(request.TargetBigrams) },
                new("@GenerationParameters", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(request) },
                new("@ExercisesJson", SqlDbType.NVarChar, -1) { Value = JsonSerializer.Serialize(exercises) }
            ], cancellationToken);
            return await ReadAsync(reader, userId, batchId, request.LayoutId, cancellationToken)
                ?? throw new InvalidOperationException("Missing persisted batch.");
        }
        catch (SqlException error) when (error.Number == 50001)
        {
            throw new AdaptiveGenerationException(AdaptiveGenerationFailure.DuplicateBatch);
        }
    }

    public async Task<AdaptiveExerciseBatch?> GetAsync(string userId, Guid batchId, CancellationToken cancellationToken = default)
    {
        Scope(userId, batchId);
        cancellationToken.ThrowIfCancellationRequested();
        using var reader = await sql.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseBatch",
            [new("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
             new("@BatchId", SqlDbType.UniqueIdentifier) { Value = batchId }], cancellationToken);
        return await ReadAsync(reader, userId, batchId, null, cancellationToken);
    }

    public async Task<DateTime?> GetLatestCreatedAtAsync(string userId, int layoutId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (userId.Length > 450) throw new ArgumentException("Invalid user scope.", nameof(userId));
        if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
        using var reader = await sql.ExecuteReaderAsync("dbo.SelectAdaptiveExerciseBatch",
            [new("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
             new("@LayoutId", SqlDbType.Int) { Value = layoutId }], cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Missing batch cutoff result.");
        return reader.IsDBNull(0) ? null : reader.GetDateTime(0);
    }

    private static async Task<AdaptiveExerciseBatch?> ReadAsync(DbDataReader reader, string userId, Guid batchId,
        int? expectedLayout, CancellationToken cancellationToken)
    {
        var rows = new List<PersistedBatchExercise>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var exercise = AdaptiveExerciseMapper.Map(reader);
            if (reader.GetGuid(reader.GetOrdinal("BatchId")) != batchId || exercise.UserId != userId
                || (expectedLayout.HasValue && exercise.LayoutId != expectedLayout))
                throw new InvalidOperationException("Unexpected batch scope.");
            var type = reader.GetString(reader.GetOrdinal("ExerciseType"));
            if (!Enum.TryParse<AdaptationExerciseType>(type, out var parsed) || parsed.ToString() != type || !Enum.IsDefined(parsed))
                throw new InvalidOperationException("Unexpected exercise type.");
            rows.Add(new(reader.GetInt32(reader.GetOrdinal("ExerciseOrder")), parsed, exercise));
        }
        if (rows.Count == 0) return null;
        var ordered = rows.OrderBy(e => e.Order).ToArray();
        if (ordered.Length != 4 || ordered.Select(e => e.Exercise.Id).Distinct().Count() != 4
            || ordered.Any(e => e.Exercise.LayoutId != ordered[0].Exercise.LayoutId)
            || ordered.Where((e, i) => e.Order != i + 1 || e.Type != (AdaptationExerciseType)i).Any())
            throw new InvalidOperationException("Incomplete or inconsistent persisted batch.");
        return new(batchId, ordered[0].Exercise.LayoutId, ordered);
    }

    private static void Scope(string userId, Guid batchId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (userId.Length > 450 || batchId == Guid.Empty) throw new ArgumentException("Invalid batch scope.");
    }
}
