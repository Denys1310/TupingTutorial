using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to UserCharacterSkill entities.
    /// </summary>
    public static class UserCharacterSkillMapper
    {
        /// <summary>
        /// Maps a UserCharacterSkill row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static UserCharacterSkill Map(DbDataReader dr)
        {
            return new UserCharacterSkill
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                Character = dr.GetString(dr.GetOrdinal("Character")),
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
