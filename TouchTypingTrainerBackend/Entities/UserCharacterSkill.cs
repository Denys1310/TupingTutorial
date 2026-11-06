namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Database row and response model for UserCharacterSkill.
    /// </summary>
    public class UserCharacterSkill
    {
        /// <summary>
        /// Id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// User Id.
        /// </summary>
        public string UserId { get; set; } = null!;

        /// <summary>
        /// Layout Id.
        /// </summary>
        public int LayoutId { get; set; }

        /// <summary>
        /// Unicode text, not a single UTF-16 char.
        /// </summary>
        public string Character { get; set; } = null!;

        /// <summary>
        /// 1 = Exercise, 2 = Testing, 3 = AdaptiveExercise; distinct from legacy ResultType.
        /// </summary>
        public byte SourceType { get; set; }

        /// <summary>
        /// Total Attempts.
        /// </summary>
        public int TotalAttempts { get; set; }

        /// <summary>
        /// Error Count.
        /// </summary>
        public int ErrorCount { get; set; }

        /// <summary>
        /// Average Latency Ms.
        /// </summary>
        public double? AverageLatencyMs { get; set; }

        /// <summary>
        /// Difficulty Score.
        /// </summary>
        public double? DifficultyScore { get; set; }

        /// <summary>
        /// UTC aggregate update time.
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}
