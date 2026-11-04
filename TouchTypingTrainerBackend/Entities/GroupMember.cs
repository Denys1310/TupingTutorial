using Microsoft.AspNetCore.Identity;

namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Lnk group entity for advisors and participants.
    /// </summary>
    public class GroupMember
    {
        /// <summary>
        /// Lnk group advisor participant identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Lnk group advisor identifier.
        /// </summary>
        public string AdvisorId { get; set; }

        /// <summary>
        /// Lnk group advisor.
        /// </summary>
        public IdentityUser Advisor { get; set; }

        /// <summary>
        /// Lnk group participant identifier.
        /// </summary>
        public string ParticipantId { get; set; }

        /// <summary>
        /// Lnk group participant.
        /// </summary>
        public IdentityUser Participant { get; set; }

        /// <summary>
        /// Lnk group identifier.
        /// </summary>
        public int GroupId { get; set; }

        /// <summary>
        /// Lnk group.
        /// </summary>
        public Group Group { get; set; }
    }
}
