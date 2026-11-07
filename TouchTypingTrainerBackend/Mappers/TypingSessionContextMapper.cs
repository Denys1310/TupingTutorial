using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>Maps finalized TypingSessionContext table columns.</summary>
    public static class TypingSessionContextMapper
    {
        public static TypingSessionContext Map(DbDataReader dr)
        {
            return new TypingSessionContext
            {
                Id = dr.GetInt32(dr.GetOrdinal("Id")),
                UserResultId = dr.IsDBNull(dr.GetOrdinal("UserResultId")) ? null : dr.GetInt32(dr.GetOrdinal("UserResultId")),
                AdaptiveExerciseResultId = dr.IsDBNull(dr.GetOrdinal("AdaptiveExerciseResultId")) ? null : dr.GetInt32(dr.GetOrdinal("AdaptiveExerciseResultId")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutId")),
                StartedAt = dr.GetDateTime(dr.GetOrdinal("StartedAt")),
                CompletedAt = dr.GetDateTime(dr.GetOrdinal("CompletedAt")),
                DurationMs = dr.GetInt64(dr.GetOrdinal("DurationMs")),
                TextSnapshot = dr.GetString(dr.GetOrdinal("TextSnapshot"))
            };
        }
    }
}
