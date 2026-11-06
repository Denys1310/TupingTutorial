namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Database row and response model for UserCharacterConfusion.
    /// </summary>
    public class UserCharacterConfusion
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
        /// Expected Character.
        /// </summary>
        public string ExpectedCharacter { get; set; } = null!;

        /// <summary>
        /// Actual Character.
        /// </summary>
        public string ActualCharacter { get; set; } = null!;

        /// <summary>
        /// 1 = Exercise, 2 = Testing, 3 = AdaptiveExercise; distinct from legacy ResultType.
        /// </summary>
        public byte SourceType { get; set; }

        /// <summary>
        /// Count.
        /// </summary>
        public int Count { get; set; }

        /// <summary>
        /// UTC aggregate update time.
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}
