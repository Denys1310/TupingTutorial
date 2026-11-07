using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>Maps finalized TypingEvent table columns without changing Unicode text.</summary>
    public static class TypingEventMapper
    {
        public static TypingEvent Map(DbDataReader dr)
        {
            return new TypingEvent
            {
                Id = dr.GetInt64(dr.GetOrdinal("Id")),
                TypingSessionContextId = dr.GetInt32(dr.GetOrdinal("TypingSessionContextId")),
                SequenceNumber = dr.GetInt32(dr.GetOrdinal("SequenceNumber")),
                Position = dr.GetInt32(dr.GetOrdinal("Position")),
                ExpectedCharacter = dr.IsDBNull(dr.GetOrdinal("ExpectedCharacter")) ? null : dr.GetString(dr.GetOrdinal("ExpectedCharacter")),
                ActualCharacter = dr.IsDBNull(dr.GetOrdinal("ActualCharacter")) ? null : dr.GetString(dr.GetOrdinal("ActualCharacter")),
                EventType = dr.GetByte(dr.GetOrdinal("EventType")),
                ElapsedMs = dr.GetInt64(dr.GetOrdinal("ElapsedMs")),
                KeyCode = dr.IsDBNull(dr.GetOrdinal("KeyCode")) ? null : dr.GetString(dr.GetOrdinal("KeyCode"))
            };
        }
    }
}
