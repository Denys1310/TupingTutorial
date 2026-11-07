namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>Stored typing session context shared by regular and adaptive results.</summary>
    public class TypingSessionContext
    {
        public int Id { get; set; }
        public int? UserResultId { get; set; }
        public int? AdaptiveExerciseResultId { get; set; }
        public int LayoutId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime CompletedAt { get; set; }
        public long DurationMs { get; set; }
        public string TextSnapshot { get; set; } = null!;
    }
}
