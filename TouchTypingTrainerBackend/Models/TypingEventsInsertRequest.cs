using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>Strongly typed batch, without a client-encoded JSON payload.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class TypingEventsInsertRequest : IValidatableObject
    {
        [JsonRequired]
        [Required]
        [MinLength(1)]
        public List<TypingEventCreateRequest> Events { get; set; } = null!;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Events is null)
            {
                yield break;
            }
            var sequences = new HashSet<int>();
            for (var index = 0; index < Events.Count; index++)
            {
                var item = Events[index];
                var path = $"{nameof(Events)}[{index}]";
                if (item is null)
                {
                    yield return new ValidationResult("Events must not contain null entries.", new[] { path });
                    continue;
                }
                var errors = new List<ValidationResult>();
                Validator.TryValidateObject(item, new ValidationContext(item), errors, true);
                foreach (var error in errors)
                {
                    yield return new ValidationResult(error.ErrorMessage,
                        error.MemberNames.Select(member => $"{path}.{member}"));
                }
                if (!sequences.Add(item.SequenceNumber))
                {
                    yield return new ValidationResult("Sequence numbers must be unique within the batch.", new[] { $"{path}.SequenceNumber" });
                }
            }
            long previousElapsedMs = -1;
            foreach (var item in Events.Where(item => item is not null).OrderBy(item => item.SequenceNumber))
            {
                if (item.ElapsedMs < previousElapsedMs)
                {
                    yield return new ValidationResult("ElapsedMs must be nondecreasing in sequence order.", new[] { nameof(Events) });
                    break;
                }
                previousElapsedMs = item.ElapsedMs;
            }
        }
    }
}
