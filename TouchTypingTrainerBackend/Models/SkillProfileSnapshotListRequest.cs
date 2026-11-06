using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for SkillProfileSnapshotListRequest.
    /// </summary>
    public class SkillProfileSnapshotListRequest
    {
        /// <summary>
        /// Optional layout filter.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int? LayoutId { get; set; }
    }
}
