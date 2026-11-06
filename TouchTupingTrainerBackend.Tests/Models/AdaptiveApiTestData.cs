using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Models;

internal static class AdaptiveApiTestData
{
    internal static AdaptiveExerciseCreateRequest ExerciseRequest() => new()
    {
        LayoutId = 1,
        StudySet = "ї\U0001F642e\u0301",
        Strategy = "manual",
        StrategyVersion = "1.0",
        TargetCharacters = JsonSerializer.Deserialize<JsonElement>("[ \"ї\", \"\\uD83D\\uDE42\" ]"),
        TargetCombinations = JsonSerializer.Deserialize<JsonElement>("[]"),
        GenerationParameters = JsonSerializer.Deserialize<JsonElement>("{ \"weight\": 1.250 }")
    };

    internal static AdaptiveExerciseResultCreateRequest ResultRequest(int exerciseId = 1) => new()
    {
        AdaptiveExerciseId = exerciseId,
        Accuracy = 98.75m,
        Speed = 250.25m,
        StartedAt = new DateTime(2026, 11, 6, 10, 0, 0, 123, DateTimeKind.Utc),
        CompletedAt = new DateTime(2026, 11, 6, 10, 1, 0, 456, DateTimeKind.Utc)
    };

    internal static AdaptiveExercise Exercise(string userId = "user-a", int id = 1) => new()
    {
        Id = id,
        UserId = userId,
        LayoutId = 1,
        StudySet = "ї\U0001F642e\u0301",
        Strategy = "manual",
        StrategyVersion = "1.0",
        TargetCharacters = "[ \"ї\", \"\\uD83D\\uDE42\" ]",
        TargetCombinations = "[]",
        GenerationParameters = "{ \"weight\": 1.250 }",
        CreatedAt = new DateTime(2026, 11, 6, 10, 0, 0, 123)
    };
}
