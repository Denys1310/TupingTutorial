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
        public int? LayoutId { get; set; }

        /// <summary>
        /// Optional source filter: 1 = Exercise, 2 = Testing, 3 = AdaptiveExercise.
        /// </summary>
        public byte? SourceType { get; set; }
    }
}
