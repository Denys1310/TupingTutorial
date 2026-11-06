using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to UserCombinationSkill entities.
    /// </summary>
    public static class UserCombinationSkillMapper
    {
        /// <summary>
        /// Maps a UserCombinationSkill row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static UserCombinationSkill Map(DbDataReader dr)
        {
            return new UserCombinationSkill
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                Combination = dr.GetString(dr.GetOrdinal("Combination")),
                SourceType = dr.GetByte(dr.GetOrdinal("SourceType")),
                TotalAttempts = dr.GetInt32(dr.GetOrdinal("TotalAttempts")),
                ErrorCount = dr.GetInt32(dr.GetOrdinal("ErrorCount")),
                AverageLatencyMs = dr.IsDBNull(dr.GetOrdinal("AverageLatencyMs")) ? null : dr.GetDouble(dr.GetOrdinal("AverageLatencyMs")),
                DifficultyScore = dr.IsDBNull(dr.GetOrdinal("DifficultyScore")) ? null : dr.GetDouble(dr.GetOrdinal("DifficultyScore")),
                UpdatedAt = dr.GetDateTime(dr.GetOrdinal("UpdatedAt"))
            };
        }
    }
}
