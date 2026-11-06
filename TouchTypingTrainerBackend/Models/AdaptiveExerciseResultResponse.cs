namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Current-user AdaptiveExerciseResult response. All timestamps are UTC.
    /// </summary>
    public class AdaptiveExerciseResultResponse
    {
        public int Id { get; set; }
        public int AdaptiveExerciseId { get; set; }
        public decimal Accuracy { get; set; }
        public decimal Speed { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime CompletedAt { get; set; }
    }
}
