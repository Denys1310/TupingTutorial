namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// Layout key entity.
    /// </summary>
    public class LayoutKey
    {
        /// <summary>
        /// The key index.
        /// </summary>
        public int Index { get; set; }

        /// <summary>
        /// The key value.
        /// </summary>
        public char Value { get; set; }

        /// <summary>
        /// The key shift value.
        /// </summary>
        public char ShiftValue { get; set; }
    }
}
