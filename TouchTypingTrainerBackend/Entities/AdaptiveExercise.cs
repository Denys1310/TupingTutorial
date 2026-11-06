namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Database row and response model for AdaptiveExercise.
    /// </summary>
    public class AdaptiveExercise
    {
        /// <summary>
        /// Id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Study Set.
        /// </summary>
        public string StudySet { get; set; } = null!;

        /// <summary>
        /// User Id.
        /// </summary>
        public string UserId { get; set; } = null!;

        /// <summary>
        /// Layout Id.
        /// </summary>
        public int LayoutId { get; set; }

        /// <summary>
        /// Strategy.
        /// </summary>
        public string Strategy { get; set; } = null!;

        /// <summary>
        /// Strategy Version.
        /// </summary>
        public string StrategyVersion { get; set; } = null!;

        /// <summary>
        /// Raw JSON object or array. Future response mapping must parse this into a JSON value, not serialize the string again.
        /// </summary>
        public string TargetCharacters { get; set; } = null!;

        /// <summary>
        /// Raw JSON object or array; use the same mapping strategy as TargetCharacters.
        /// </summary>
        public string TargetCombinations { get; set; } = null!;

        /// <summary>
        /// Raw JSON object or array; use the same mapping strategy as TargetCharacters.
        /// </summary>
        public string GenerationParameters { get; set; } = null!;

        /// <summary>
        /// UTC generation time supplied by the database.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
