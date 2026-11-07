namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>One stored typing event; positions and sequence numbers are zero-based.</summary>
    public class TypingEvent
    {
        public long Id { get; set; }
        public int TypingSessionContextId { get; set; }
        public int SequenceNumber { get; set; }
        public int Position { get; set; }
        public string? ExpectedCharacter { get; set; }
        public string? ActualCharacter { get; set; }
        /// <summary>0: Input, 1: Backspace, 2: Delete.</summary>
        public byte EventType { get; set; }
        public long ElapsedMs { get; set; }
        public string? KeyCode { get; set; }
    }
}
