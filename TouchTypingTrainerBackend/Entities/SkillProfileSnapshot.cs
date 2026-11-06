namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Database row and response model for SkillProfileSnapshot.
    /// </summary>
    public class SkillProfileSnapshot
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
        /// Optional legacy result reference; not an adaptive result identifier.
        /// </summary>
        public int? UserResultId { get; set; }

        /// <summary>
        /// Raw JSON object or array with no defined application schema. Future response mapping must parse this into a JSON value, not serialize the string again.
        /// </summary>
        public string ProfileData { get; set; } = null!;

        /// <summary>
        /// Algorithm Version.
        /// </summary>
        public string AlgorithmVersion { get; set; } = null!;

        /// <summary>
        /// UTC snapshot creation time supplied by the database.
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}
