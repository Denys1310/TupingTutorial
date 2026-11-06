using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to UserCharacterConfusion entities.
    /// </summary>
    public static class UserCharacterConfusionMapper
    {
        /// <summary>
        /// Maps a UserCharacterConfusion row without changing stored text or timestamp values.
        /// </summary>
        /// <param name="dr">A reader positioned on the row to map.</param>
        public static UserCharacterConfusion Map(DbDataReader dr)
        {
            return new UserCharacterConfusion
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                UserId = dr.GetString(dr.GetOrdinal("UserId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                ExpectedCharacter = dr.GetString(dr.GetOrdinal("ExpectedCharacter")),
                ActualCharacter = dr.GetString(dr.GetOrdinal("ActualCharacter")),
                SourceType = dr.GetByte(dr.GetOrdinal("SourceType")),
                Count = dr.GetInt32(dr.GetOrdinal("Count")),
                UpdatedAt = dr.GetDateTime(dr.GetOrdinal("UpdatedAt"))
            };
        }
    }
}
