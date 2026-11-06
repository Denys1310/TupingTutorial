using Microsoft.Data.SqlClient;
using System.Data;
using TouchTypingTrainerBackend.Helpers;

namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped AdaptiveExercise database operations.
    /// </summary>
    public class AdaptiveExerciseRepository : IAdaptiveExerciseRepository
    {
        readonly private ISprocHelper _sh;

        /// <summary>
        /// DI constructor.
        /// </summary>
        public AdaptiveExerciseRepository(ISprocHelper sprocHelper)
        {
            _sh = sprocHelper;
        }

        /// <inheritdoc />
        public async Task<List<AdaptiveExercise>> GetAdaptiveExercisesAsync(string userId, int? layoutId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectAdaptiveExercises";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = (object?)layoutId ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<AdaptiveExercise>();

            while (await dr.ReadAsync())
            {
                results.Add(AdaptiveExerciseMapper.Map(dr));
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<AdaptiveExercise?> GetAdaptiveExerciseByIdAsync(string userId, int id)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectAdaptiveExerciseById";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Id", SqlDbType.Int) { Value = id },
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            return await dr.ReadAsync() ? AdaptiveExerciseMapper.Map(dr) : null;
        }

        /// <inheritdoc />
        public async Task<int> InsertAdaptiveExerciseAsync(string userId, AdaptiveExercise exercise)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentNullException.ThrowIfNull(exercise);

            var sprocName = "dbo.InsertAdaptiveExercise";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@LayoutId", SqlDbType.Int) { Value = exercise.LayoutId },
                new SqlParameter("@StudySet", SqlDbType.NVarChar, -1) { Value = exercise.StudySet },
                new SqlParameter("@Strategy", SqlDbType.NVarChar, 50) { Value = exercise.Strategy },
                new SqlParameter("@StrategyVersion", SqlDbType.NVarChar, 30) { Value = exercise.StrategyVersion },
                new SqlParameter("@TargetCharacters", SqlDbType.NVarChar, -1) { Value = exercise.TargetCharacters },
                new SqlParameter("@TargetCombinations", SqlDbType.NVarChar, -1) { Value = exercise.TargetCombinations },
                new SqlParameter("@GenerationParameters", SqlDbType.NVarChar, -1) { Value = exercise.GenerationParameters }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            if (!await dr.ReadAsync())
            {
                throw new InvalidOperationException("dbo.InsertAdaptiveExercise did not return a generated Id.");
            }

            return dr.GetInt32(dr.GetOrdinal("Id"));
        }
    }
}
