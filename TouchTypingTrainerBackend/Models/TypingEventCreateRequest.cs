using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>Event input; the session identifier belongs in the route.</summary>
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public class TypingEventCreateRequest
    {
        [JsonRequired]
        [Range(0, int.MaxValue)]
        public int SequenceNumber { get; set; }
        [JsonRequired]
        [Range(0, int.MaxValue)]
        public int Position { get; set; }
        public string? ExpectedCharacter { get; set; }
        public string? ActualCharacter { get; set; }
        /// <summary>0: Input, 1: Backspace, 2: Delete.</summary>
        [JsonRequired]
        [Range(0, 2)]
        public byte EventType { get; set; }
        [JsonRequired]
        [Range(typeof(long), "0", "9223372036854775807")]
        public long ElapsedMs { get; set; }
        [StringLength(100)]
        public string? KeyCode { get; set; }
    }
}
