using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Client request model for AdaptiveExerciseCreateRequest.
    /// </summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class AdaptiveExerciseCreateRequest : IValidatableObject
    {
        /// <summary>
        /// Study Set.
        /// </summary>
        [Required]
        public string StudySet { get; set; } = null!;

        /// <summary>
        /// Layout Id.
        /// </summary>
        [Range(1, int.MaxValue)]
        public int LayoutId { get; set; }

        /// <summary>
        /// Strategy.
        /// </summary>
        [Required, StringLength(50)]
        public string Strategy { get; set; } = null!;

        /// <summary>
        /// Strategy Version.
        /// </summary>
        [Required, StringLength(30)]
        public string StrategyVersion { get; set; } = null!;

        /// <summary>
        /// JSON object or array; passed to SQL as raw JSON text without serializing it again.
        /// </summary>
        public JsonElement TargetCharacters { get; set; }

        /// <summary>
        /// JSON object or array, without an application-specific schema.
        /// </summary>
        public JsonElement TargetCombinations { get; set; }

        /// <summary>
        /// JSON object or array, without an application-specific schema.
        /// </summary>
        public JsonElement GenerationParameters { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (var field in new[]
            {
                (nameof(TargetCharacters), TargetCharacters),
                (nameof(TargetCombinations), TargetCombinations),
                (nameof(GenerationParameters), GenerationParameters)
            })
            {
                if (field.Item2.ValueKind != JsonValueKind.Object && field.Item2.ValueKind != JsonValueKind.Array)
                {
                    yield return new ValidationResult("A JSON object or array is required.", new[] { field.Item1 });
                }
            }
        }
    }
}
