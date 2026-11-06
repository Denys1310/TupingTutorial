using System.ComponentModel.DataAnnotations;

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
        [Range(1, int.MaxValue)]
        public int? LayoutId { get; set; }
    }
}
