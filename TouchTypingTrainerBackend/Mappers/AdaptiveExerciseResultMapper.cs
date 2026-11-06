using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to AdaptiveExerciseResult entities.
    /// </summary>
    public static class AdaptiveExerciseResultMapper
    {
        /// <summary>
        /// Maps a AdaptiveExerciseResult row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static AdaptiveExerciseResult Map(DbDataReader dr)
        {
            return new AdaptiveExerciseResult
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                AdaptiveExerciseId = dr.GetInt32(dr.GetOrdinal("AdaptiveExerciseId")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                Accuracy = dr.GetDecimal(dr.GetOrdinal("Accuracy")),
                Speed = dr.GetDecimal(dr.GetOrdinal("Speed")),
                StartedAt = dr.GetDateTime(dr.GetOrdinal("StartedAt")),
                CompletedAt = dr.GetDateTime(dr.GetOrdinal("CompletedAt"))
            };
        }
    }
}
