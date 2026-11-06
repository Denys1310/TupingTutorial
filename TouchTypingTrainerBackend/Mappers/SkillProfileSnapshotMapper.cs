using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to SkillProfileSnapshot entities.
    /// </summary>
    public static class SkillProfileSnapshotMapper
    {
        /// <summary>
        /// Maps a SkillProfileSnapshot row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static SkillProfileSnapshot Map(DbDataReader dr)
        {
            return new SkillProfileSnapshot
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                UserResultId = dr.IsDBNull(dr.GetOrdinal("UserResultId")) ? null : dr.GetInt32(dr.GetOrdinal("UserResultId")),
                ProfileData = dr.GetString(dr.GetOrdinal("ProfileData")),
                AlgorithmVersion = dr.GetString(dr.GetOrdinal("AlgorithmVersion")),
                CreatedAt = dr.GetDateTime(dr.GetOrdinal("CreatedAt"))
            };
        }
    }
}
