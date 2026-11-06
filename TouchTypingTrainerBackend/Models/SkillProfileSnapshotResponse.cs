using System.Text.Json;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Current-user SkillProfileSnapshot response. All timestamps are UTC.
    /// </summary>
    public class SkillProfileSnapshotResponse
    {
        public int Id { get; set; }
        public int LayoutId { get; set; }
        public int? UserResultId { get; set; }
        public JsonElement ProfileData { get; set; }
        public string AlgorithmVersion { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
