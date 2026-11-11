using Microsoft.Data.SqlClient;
using System.Data;
using System.Text.Json;
using TouchTypingTrainerBackend.Helpers;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped SkillStatistics database operations.
    /// </summary>
    public class SkillStatisticsRepository : ISkillStatisticsRepository
    {
        readonly private ISprocHelper _sh;

        /// <summary>
        /// DI constructor.
        /// </summary>
        public SkillStatisticsRepository(ISprocHelper sprocHelper)
        {
            _sh = sprocHelper;
        }

        /// <inheritdoc />
        public async Task<RegularSkillProfilePersistenceResult> ReplaceRegularSkillProfileAsync(string userId, int layoutId,
            AggregatedSkillProfile profile, string algorithmVersion, int expectedSnapshotId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            if (userId.Length > 450) throw new ArgumentException("Maximum 450 UTF-16 units.", nameof(userId));
            if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
            ArgumentException.ThrowIfNullOrWhiteSpace(algorithmVersion);
            if (algorithmVersion.Length > 30) throw new ArgumentException("Maximum 30 UTF-16 units.", nameof(algorithmVersion));
            if (expectedSnapshotId < 0) throw new ArgumentOutOfRangeException(nameof(expectedSnapshotId));
            ArgumentNullException.ThrowIfNull(profile);
            ValidateProfile(profile, layoutId);
            cancellationToken.ThrowIfCancellationRequested();

            // Default options preserve the SQL contract's PascalCase, null LayoutId and computed ErrorRate fields.
            var profileJson = JsonSerializer.Serialize(profile);
            // ISprocHelper has no command cancellation parameter. Row reads can be cancelled.
            using var dr = await _sh.ExecuteReaderAsync("dbo.ReplaceRegularSkillProfile", new[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = layoutId },
                new SqlParameter("@AlgorithmVersion", SqlDbType.NVarChar, 30) { Value = algorithmVersion },
                new SqlParameter("@ProfileJson", SqlDbType.NVarChar, -1) { Value = profileJson },
                new SqlParameter("@ExpectedSnapshotId", SqlDbType.Int) { Value = expectedSnapshotId }
            });
            if (!await dr.ReadAsync(cancellationToken))
                throw new InvalidOperationException("ReplaceRegularSkillProfile returned no persistence result.");
            return new(dr.GetInt32(dr.GetOrdinal("SnapshotId")), dr.GetDateTime(dr.GetOrdinal("PersistedAt")));
        }

        private static void ValidateProfile(AggregatedSkillProfile profile, int layoutId)
        {
            static void Require(bool condition)
            {
                if (!condition) throw new ArgumentException("Malformed or inconsistent regular skill profile.", nameof(profile));
            }
            static bool Key(string? value, int length) => value?.Length == length && !value.Any(char.IsSurrogate);

            Require(profile.Sources is not null && profile.ContributingSessionCount >= 0);
            Require(profile.ContributingSessionCount == 0
                ? profile.LayoutId is null && profile.Sources!.Count == 0
                : profile.LayoutId == layoutId);
            var types = new HashSet<byte>();
            long sessions = 0;
            foreach (var source in profile.Sources!)
            {
                Require(source is not null);
                Require(source!.ResultType is 0 or 1 && types.Add(source.ResultType) && source.ContributingSessionCount > 0);
                Require(source.Characters is not null && source.Combinations is not null && source.Confusions is not null);
                sessions += source.ContributingSessionCount;
                var characters = new Dictionary<string, AggregatedCharacterSkill>(StringComparer.Ordinal);
                foreach (var c in source.Characters!)
                {
                    Require(c is not null && Key(c.Character, 1));
                    Require(c!.TotalAttempts > 0 && c.ErrorCount >= 0 && c.ErrorCount < c.TotalAttempts
                        && c.ContributingSessionCount > 0 && c.ContributingSessionCount <= source.ContributingSessionCount
                        && c.ContributingSessionCount <= c.TotalAttempts - c.ErrorCount);
                    Require(characters.TryAdd(c.Character, c));
                }
                var pairs = new HashSet<(string, string)>();
                var errors = new Dictionary<string, long>(StringComparer.Ordinal);
                foreach (var c in source.Confusions!)
                {
                    Require(c is not null && Key(c.ExpectedCharacter, 1) && Key(c.ActualCharacter, 1));
                    Require(c!.ExpectedCharacter != c.ActualCharacter && c.Count > 0 && c.ContributingSessionCount > 0
                        && c.ContributingSessionCount <= c.Count);
                    Require(characters.ContainsKey(c.ExpectedCharacter) && pairs.Add((c.ExpectedCharacter, c.ActualCharacter)));
                    Require(c.ContributingSessionCount <= characters[c.ExpectedCharacter].ContributingSessionCount);
                    errors[c.ExpectedCharacter] = errors.GetValueOrDefault(c.ExpectedCharacter) + c.Count;
                }
                foreach (var c in characters.Values) Require(errors.GetValueOrDefault(c.Character) == c.ErrorCount);
                var bigrams = new HashSet<string>(StringComparer.Ordinal);
                long occurrences = 0;
                foreach (var b in source.Combinations!)
                {
                    Require(b is not null && Key(b.Bigram, 2));
                    Require(b!.TotalOccurrences > 0 && b.ErrorOccurrences >= 0 && b.ErrorOccurrences <= b.TotalOccurrences
                        && b.ContributingSessionCount > 0 && b.ContributingSessionCount <= source.ContributingSessionCount
                        && b.ContributingSessionCount <= b.TotalOccurrences && bigrams.Add(b.Bigram));
                    Require(b.Bigram.All(c => characters.ContainsKey(c.ToString())));
                    var first = characters[b.Bigram[0].ToString()];
                    var second = characters[b.Bigram[1].ToString()];
                    Require(b.ContributingSessionCount <= Math.Min(first.ContributingSessionCount, second.ContributingSessionCount)
                        && b.TotalOccurrences <= first.TotalAttempts - first.ErrorCount
                        && b.TotalOccurrences <= second.TotalAttempts - second.ErrorCount
                        && b.ErrorOccurrences <= (long)first.ErrorCount + second.ErrorCount);
                    Require(first.Character != second.Character
                        || b.TotalOccurrences <= first.TotalAttempts - first.ErrorCount - first.ContributingSessionCount);
                    occurrences += b.TotalOccurrences;
                }
                var positions = characters.Values.Sum(c => (long)c.TotalAttempts - c.ErrorCount);
                var minNonempty = characters.Count == 0 ? 0 : characters.Values.Max(c => c.ContributingSessionCount);
                Require(positions - occurrences >= minNonempty && positions - occurrences <= source.ContributingSessionCount);
            }
            Require(sessions == profile.ContributingSessionCount);
        }

        /// <inheritdoc />
        public async Task<List<UserCharacterSkill>> GetUserCharacterSkillsAsync(string userId, int? layoutId = null, byte? sourceType = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectUserCharacterSkills";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = (object?)layoutId ?? DBNull.Value },
                new SqlParameter("@SourceType", SqlDbType.TinyInt) { Value = (object?)sourceType ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<UserCharacterSkill>();

            while (await dr.ReadAsync())
            {
                results.Add(UserCharacterSkillMapper.Map(dr));
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<UserCombinationSkill>> GetUserCombinationSkillsAsync(string userId, int? layoutId = null, byte? sourceType = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectUserCombinationSkills";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = (object?)layoutId ?? DBNull.Value },
                new SqlParameter("@SourceType", SqlDbType.TinyInt) { Value = (object?)sourceType ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<UserCombinationSkill>();

            while (await dr.ReadAsync())
            {
                results.Add(UserCombinationSkillMapper.Map(dr));
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<UserCharacterConfusion>> GetUserCharacterConfusionsAsync(string userId, int? layoutId = null, byte? sourceType = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectUserCharacterConfusions";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = (object?)layoutId ?? DBNull.Value },
                new SqlParameter("@SourceType", SqlDbType.TinyInt) { Value = (object?)sourceType ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<UserCharacterConfusion>();

            while (await dr.ReadAsync())
            {
                results.Add(UserCharacterConfusionMapper.Map(dr));
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<List<SkillProfileSnapshot>> GetSkillProfileSnapshotsAsync(string userId, int? layoutId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectSkillProfileSnapshots";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = (object?)layoutId ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<SkillProfileSnapshot>();

            while (await dr.ReadAsync())
            {
                results.Add(SkillProfileSnapshotMapper.Map(dr));
            }

            return results;
        }
    }
}
