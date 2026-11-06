namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Current-user UserCombinationSkill response. All timestamps are UTC.
    /// </summary>
    public class UserCombinationSkillResponse
    {
        public int Id { get; set; }
        public int LayoutId { get; set; }
        public string Combination { get; set; } = null!;
        public byte SourceType { get; set; }
        public int TotalAttempts { get; set; }
        public int ErrorCount { get; set; }
        public double? AverageLatencyMs { get; set; }
        public double? DifficultyScore { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
