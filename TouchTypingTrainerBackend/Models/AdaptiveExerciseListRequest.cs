namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseListRequest.
    /// </summary>
    public class AdaptiveExerciseListRequest
    {
        /// <summary>
        /// Optional layout filter; null selects all layouts for the current user.
        /// </summary>
        public int? LayoutId { get; set; }
    }
}
