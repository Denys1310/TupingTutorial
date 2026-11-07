using System.ComponentModel.DataAnnotations;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>Route input for session and event retrieval or event submission.</summary>
    public class TypingSessionDetailRequest
    {
        [Range(1, int.MaxValue)]
        public int SessionId { get; set; }
    }
}
