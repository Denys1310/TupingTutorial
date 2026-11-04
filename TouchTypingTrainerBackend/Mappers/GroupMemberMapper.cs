using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to GroupMember entities.
    /// </summary>
    public static class GroupMemberMapper
    {
        /// <summary>
        /// Maps a lnk group advisor participant.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped GroupAdvisorParticipant.</returns>
        public static GroupMember Map(DbDataReader dr)
        {
            return new GroupMember
            {
                Id = dr.GetInt32(dr.GetOrdinal("GroupAdvisorParticipant_UID")),
                AdvisorId = dr.GetString(dr.GetOrdinal("AdvisorUserFID")),
                ParticipantId = dr.GetString(dr.GetOrdinal("ParticipantUserFID")),
                GroupId = dr.GetInt32(dr.GetOrdinal("GroupFID"))
            };
        }
    }
}
