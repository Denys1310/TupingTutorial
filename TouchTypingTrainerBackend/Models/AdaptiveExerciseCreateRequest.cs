namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseCreateRequest.
    /// </summary>
    public class AdaptiveExerciseCreateRequest
    {
        /// <summary>
        /// Study Set.
        /// </summary>
        public string StudySet { get; set; } = null!;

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
    }
}
