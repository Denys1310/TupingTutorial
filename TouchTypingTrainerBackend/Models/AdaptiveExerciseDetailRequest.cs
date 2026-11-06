using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseDetailRequest.
    /// </summary>
    public class AdaptiveExerciseDetailRequest
    {
        /// <summary>
        /// Identifier of an existing adaptive exercise.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int Id { get; set; }
    }
}
