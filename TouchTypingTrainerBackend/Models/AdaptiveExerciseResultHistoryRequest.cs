using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseResultHistoryRequest.
    /// </summary>
    public class AdaptiveExerciseResultHistoryRequest
    {
        /// <summary>
        /// Optional existing exercise identifier; null selects all results for the current user.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int? AdaptiveExerciseId { get; set; }
    }
}
