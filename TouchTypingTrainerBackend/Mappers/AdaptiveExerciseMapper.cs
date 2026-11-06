using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to AdaptiveExercise entities.
    /// </summary>
    public static class AdaptiveExerciseMapper
    {
        /// <summary>
        /// Maps a AdaptiveExercise row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static AdaptiveExercise Map(DbDataReader dr)
        {
            return new AdaptiveExercise
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                StudySet = dr.GetString(dr.GetOrdinal("StudySet")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                Strategy = dr.GetString(dr.GetOrdinal("Strategy")),
                StrategyVersion = dr.GetString(dr.GetOrdinal("StrategyVersion")),
                TargetCharacters = dr.GetString(dr.GetOrdinal("TargetCharacters")),
                TargetCombinations = dr.GetString(dr.GetOrdinal("TargetCombinations")),
                GenerationParameters = dr.GetString(dr.GetOrdinal("GenerationParameters")),
                CreatedAt = dr.GetDateTime(dr.GetOrdinal("CreatedAt"))
            };
        }
    }
}
