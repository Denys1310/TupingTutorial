using Microsoft.Data.SqlClient;
using System.Data;
using TouchTypingTrainerBackend.Helpers;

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
