namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseResultCreateRequest.
    /// </summary>
    public class AdaptiveExerciseResultCreateRequest
    {
        /// <summary>
        /// Adaptive Exercise Id.
        /// </summary>
        public int AdaptiveExerciseId { get; set; }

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
