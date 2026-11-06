namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Database row and response model for AdaptiveExerciseResult.
    /// </summary>
    public class AdaptiveExerciseResult
    {
        /// <summary>
        /// Id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Adaptive Exercise Id.
        /// </summary>
        public int AdaptiveExerciseId { get; set; }

        /// <summary>
        /// User Id.
        /// </summary>
        public string UserId { get; set; } = null!;

        /// <summary>
        /// Accuracy percentage from 0 through 100.
        /// </summary>
        public decimal Accuracy { get; set; }

        /// <summary>
        /// Nonnegative speed; the API speed unit remains to be defined.
        /// </summary>
        public decimal Speed { get; set; }

        /// <summary>
        /// UTC attempt start.
        /// </summary>
        public DateTime StartedAt { get; set; }

        /// <summary>
        /// UTC attempt completion.
        /// </summary>
        public DateTime CompletedAt { get; set; }
    }
}
