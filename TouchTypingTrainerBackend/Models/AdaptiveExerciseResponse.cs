using System.Text.Json;

namespace TouchTypingTrainerBackend.Models
{
    /// <summary>
    /// Current-user AdaptiveExercise response. All timestamps are UTC.
    /// </summary>
    public class AdaptiveExerciseResponse
    {
        public int Id { get; set; }
        public string StudySet { get; set; } = null!;
        public int LayoutId { get; set; }
        public string Strategy { get; set; } = null!;
        public string StrategyVersion { get; set; } = null!;
        public JsonElement TargetCharacters { get; set; }
        public JsonElement TargetCombinations { get; set; }
        public JsonElement GenerationParameters { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
