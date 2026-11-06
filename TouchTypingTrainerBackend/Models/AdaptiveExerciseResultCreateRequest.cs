using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseResultCreateRequest.
    /// </summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class AdaptiveExerciseResultCreateRequest : IValidatableObject
    {
        /// <summary>
        /// Adaptive Exercise Id.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int AdaptiveExerciseId { get; set; }

        /// <summary>
        /// Accuracy percentage from 0 through 100.
        /// </summary>
        [JsonRequired]
        [Range(typeof(decimal), "0", "100")]
        public decimal Accuracy { get; set; }

        /// <summary>
        /// Nonnegative speed; the API speed unit remains to be defined.
        /// </summary>
        [JsonRequired]
        [Range(typeof(decimal), "0", "99999999.99")]
        public decimal Speed { get; set; }

        /// <summary>
        /// UTC attempt start.
        /// </summary>
        public DateTime StartedAt { get; set; }

        /// <summary>
        /// UTC attempt completion.
        /// </summary>
        public DateTime CompletedAt { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (decimal.Round(Accuracy, 2) != Accuracy)
            {
                yield return new ValidationResult("Accuracy must be representable with two decimal places.", new[] { nameof(Accuracy) });
            }
            if (decimal.Round(Speed, 2) != Speed)
            {
                yield return new ValidationResult("Speed must be representable with two decimal places.", new[] { nameof(Speed) });
            }
            foreach (var field in new[] { (nameof(StartedAt), StartedAt), (nameof(CompletedAt), CompletedAt) })
            {
                if (field.Item2 == default || field.Item2.Kind != DateTimeKind.Utc)
                {
                    yield return new ValidationResult("An explicit UTC timestamp ending in Z is required.", new[] { field.Item1 });
                }
                if (field.Item2.Ticks % TimeSpan.TicksPerMillisecond != 0)
                {
                    yield return new ValidationResult("Timestamp precision must not exceed milliseconds.", new[] { field.Item1 });
                }
            }
            if (CompletedAt < StartedAt)
            {
                yield return new ValidationResult("CompletedAt must not precede StartedAt.", new[] { nameof(CompletedAt) });
            }
        }
    }
}
