using System.Text.Json;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Converts adaptive database rows to HTTP contracts without changing repository entities.
    /// </summary>
    public static class AdaptiveResponseMapper
    {
        public static AdaptiveExerciseResponse Map(AdaptiveExercise entity)
        {
            return new AdaptiveExerciseResponse
            {
                Id = entity.Id,
                StudySet = entity.StudySet,
                LayoutId = entity.LayoutId,
                Strategy = entity.Strategy,
                StrategyVersion = entity.StrategyVersion,
                TargetCharacters = ParseJson(entity.TargetCharacters),
                TargetCombinations = ParseJson(entity.TargetCombinations),
                GenerationParameters = ParseJson(entity.GenerationParameters),
                CreatedAt = DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Utc)
            };
        }

        public static AdaptiveExerciseResultResponse Map(AdaptiveExerciseResult entity)
        {
            return new AdaptiveExerciseResultResponse
            {
                Id = entity.Id,
                AdaptiveExerciseId = entity.AdaptiveExerciseId,
                Accuracy = entity.Accuracy,
                Speed = entity.Speed,
                StartedAt = DateTime.SpecifyKind(entity.StartedAt, DateTimeKind.Utc),
                CompletedAt = DateTime.SpecifyKind(entity.CompletedAt, DateTimeKind.Utc)
            };
        }

        public static UserCharacterSkillResponse Map(UserCharacterSkill entity)
        {
            return new UserCharacterSkillResponse
            {
                Id = entity.Id,
                LayoutId = entity.LayoutId,
                Character = entity.Character,
                SourceType = entity.SourceType,
                TotalAttempts = entity.TotalAttempts,
                ErrorCount = entity.ErrorCount,
                AverageLatencyMs = entity.AverageLatencyMs,
                DifficultyScore = entity.DifficultyScore,
                UpdatedAt = DateTime.SpecifyKind(entity.UpdatedAt, DateTimeKind.Utc)
            };
        }

        public static UserCombinationSkillResponse Map(UserCombinationSkill entity)
        {
            return new UserCombinationSkillResponse
            {
                Id = entity.Id,
                LayoutId = entity.LayoutId,
                Combination = entity.Combination,
                SourceType = entity.SourceType,
                TotalAttempts = entity.TotalAttempts,
                ErrorCount = entity.ErrorCount,
                AverageLatencyMs = entity.AverageLatencyMs,
                DifficultyScore = entity.DifficultyScore,
                UpdatedAt = DateTime.SpecifyKind(entity.UpdatedAt, DateTimeKind.Utc)
            };
        }

        public static UserCharacterConfusionResponse Map(UserCharacterConfusion entity)
        {
            return new UserCharacterConfusionResponse
            {
                Id = entity.Id,
                LayoutId = entity.LayoutId,
                ExpectedCharacter = entity.ExpectedCharacter,
                ActualCharacter = entity.ActualCharacter,
                SourceType = entity.SourceType,
                Count = entity.Count,
                UpdatedAt = DateTime.SpecifyKind(entity.UpdatedAt, DateTimeKind.Utc)
            };
        }

        public static SkillProfileSnapshotResponse Map(SkillProfileSnapshot entity)
        {
            return new SkillProfileSnapshotResponse
            {
                Id = entity.Id,
                LayoutId = entity.LayoutId,
                UserResultId = entity.UserResultId,
                ProfileData = ParseJson(entity.ProfileData),
                AlgorithmVersion = entity.AlgorithmVersion,
                CreatedAt = DateTime.SpecifyKind(entity.CreatedAt, DateTimeKind.Utc)
            };
        }

        private static JsonElement ParseJson(string text)
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.Clone();
        }
    }
}
