using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Shared query filters for character skills, combination skills, and character confusions.
    /// </summary>
    public class SkillStatisticsRequest
    {
        /// <summary>
        /// Optional layout filter.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int? LayoutId { get; set; }

        /// <summary>
        /// Optional source filter: 1 = Exercise, 2 = Testing, 3 = AdaptiveExercise.
        /// </summary>
        [Range(1, 3)]
        public byte? SourceType { get; set; }
    }
}
