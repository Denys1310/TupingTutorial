using Microsoft.Data.SqlClient;
using System.Data;
using TouchTypingTrainerBackend.Helpers;

namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped AdaptiveExerciseResult database operations.
    /// </summary>
    public class AdaptiveExerciseResultRepository : IAdaptiveExerciseResultRepository
    {
        readonly private ISprocHelper _sh;

        /// <summary>
        /// DI constructor.
        /// </summary>
        public AdaptiveExerciseResultRepository(ISprocHelper sprocHelper)
        {
            _sh = sprocHelper;
        }

        /// <inheritdoc />
        public async Task<List<AdaptiveExerciseResult>> GetAdaptiveExerciseResultsAsync(string userId, int? adaptiveExerciseId = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);

            var sprocName = "dbo.SelectAdaptiveExerciseResults";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@AdaptiveExerciseId", SqlDbType.Int) { Value = (object?)adaptiveExerciseId ?? DBNull.Value }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            var results = new List<AdaptiveExerciseResult>();

            while (await dr.ReadAsync())
            {
                results.Add(AdaptiveExerciseResultMapper.Map(dr));
            }

            return results;
        }

        /// <inheritdoc />
        public async Task<int> InsertAdaptiveExerciseResultAsync(string userId, AdaptiveExerciseResult result)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(userId);
            ArgumentNullException.ThrowIfNull(result);

            var sprocName = "dbo.InsertAdaptiveExerciseResult";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@AdaptiveExerciseId", SqlDbType.Int) { Value = result.AdaptiveExerciseId },
                new SqlParameter("@UserId", SqlDbType.NVarChar, 450) { Value = userId },
                new SqlParameter("@Accuracy", SqlDbType.Decimal) { Value = result.Accuracy, Precision = 5, Scale = 2 },
                new SqlParameter("@Speed", SqlDbType.Decimal) { Value = result.Speed, Precision = 10, Scale = 2 },
                new SqlParameter("@StartedAt", SqlDbType.DateTime2) { Value = result.StartedAt, Scale = 3 },
                new SqlParameter("@CompletedAt", SqlDbType.DateTime2) { Value = result.CompletedAt, Scale = 3 }
            };

            using var dr = await _sh.ExecuteReaderAsync(sprocName, parameters);
            if (!await dr.ReadAsync())
            {
                throw new InvalidOperationException("dbo.InsertAdaptiveExerciseResult did not return a generated Id.");
            }

            return dr.GetInt32(dr.GetOrdinal("Id"));
        }
    }
}
