using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>Session input; ownership is resolved from the authenticated user, never the body.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class TypingSessionContextCreateRequest : IValidatableObject
    {
        [Range(1, int.MaxValue)]
        public int? UserResultId { get; set; }
        [Range(1, int.MaxValue)]
        public int? AdaptiveExerciseResultId { get; set; }
        [JsonRequired]
        [Range(1, int.MaxValue)]
        public int LayoutId { get; set; }
        [JsonRequired]
        public DateTime StartedAt { get; set; }
        [JsonRequired]
        public DateTime CompletedAt { get; set; }
        [JsonRequired]
        [Range(typeof(long), "0", "9223372036854775807")]
        public long DurationMs { get; set; }
        [JsonRequired]
        [Required(AllowEmptyStrings = true)]
        public string TextSnapshot { get; set; } = null!;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (UserResultId.HasValue == AdaptiveExerciseResultId.HasValue)
            {
                yield return new ValidationResult("Exactly one result reference is required.",
                    new[] { nameof(UserResultId), nameof(AdaptiveExerciseResultId) });
            }
            foreach (var field in new[] { (nameof(StartedAt), StartedAt), (nameof(CompletedAt), CompletedAt) })
            {
                if (field.Item2.Kind != DateTimeKind.Utc)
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
