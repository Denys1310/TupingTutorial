using System.Data;
using Microsoft.Data.SqlClient;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories;

public sealed class AdaptiveGenerationRepository(ISprocHelper sql) : IAdaptiveGenerationRepository
{
    public async Task<AdaptiveEligibility> GetEligibilityAsync(string userId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (userId.Length > 450) throw new ArgumentException("Invalid user identifier.");
        cancellationToken.ThrowIfCancellationRequested();
        using var reader = await sql.ExecuteReaderAsync("dbo.SelectAdaptiveGenerationEligibility",
            [new("@UserId", SqlDbType.NVarChar, 450) { Value = userId }], cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Missing eligibility result.");
        return new(reader.GetInt32(reader.GetOrdinal("CompletedLessons")), reader.GetInt32(reader.GetOrdinal("CompletedTests")));
    }

    public async Task<IReadOnlyCollection<string>?> GetLayoutCharactersAsync(int layoutId, CancellationToken cancellationToken = default)
    {
        if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
        cancellationToken.ThrowIfCancellationRequested();
        using var reader = await sql.ExecuteReaderAsync("dbo.SelectAdaptiveGenerationLayout",
            [new("@LayoutId", SqlDbType.Int) { Value = layoutId }], cancellationToken);
        var found = false;
        var characters = new HashSet<string>(StringComparer.Ordinal);
        while (await reader.ReadAsync(cancellationToken))
        {
            found = true;
            foreach (var name in new[] { "Value", "ShiftValue" })
                if (!reader.IsDBNull(reader.GetOrdinal(name))) characters.Add(reader.GetString(reader.GetOrdinal(name)));
        }
        return found ? characters.OrderBy(c => c, StringComparer.Ordinal).ToArray() : null;
    }
}
