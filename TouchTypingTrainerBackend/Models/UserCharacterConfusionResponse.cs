namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Current-user UserCharacterConfusion response. All timestamps are UTC.
    /// </summary>
    public class UserCharacterConfusionResponse
    {
        public int Id { get; set; }
        public int LayoutId { get; set; }
        public string ExpectedCharacter { get; set; } = null!;
        public string ActualCharacter { get; set; } = null!;
        public byte SourceType { get; set; }
        public int Count { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
