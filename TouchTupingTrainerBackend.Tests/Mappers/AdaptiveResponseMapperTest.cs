using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Mappers;

public class AdaptiveResponseMapperTest
{
    [Fact]
    public void ExerciseResponse_ShouldPreserveUnicodeAndJsonStructureWithoutMutatingEntity()
    {
        var entity = AdaptiveApiTestData.Exercise();
        var originalText = entity.TargetCharacters;

        var response = AdaptiveResponseMapper.Map(entity);
        var json = JsonSerializer.SerializeToElement(response, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal(JsonValueKind.Array, json.GetProperty("targetCharacters").ValueKind);
        Assert.Equal("ї", json.GetProperty("targetCharacters")[0].GetString());
        Assert.Equal("\U0001F642", json.GetProperty("targetCharacters")[1].GetString());
        Assert.Equal(JsonValueKind.Object, json.GetProperty("generationParameters").ValueKind);
        Assert.Equal(1.250m, json.GetProperty("generationParameters").GetProperty("weight").GetDecimal());
        Assert.Equal(entity.StudySet, response.StudySet);
        Assert.Equal(DateTimeKind.Utc, response.CreatedAt.Kind);
        Assert.Equal(DateTimeKind.Unspecified, entity.CreatedAt.Kind);
        Assert.Equal(originalText, entity.TargetCharacters);
        Assert.False(json.TryGetProperty("userId", out _));
    }

    [Fact]
    public void StatisticsAndResultResponses_ShouldPreserveNullsPrecisionAndUtcValues()
    {
        var result = AdaptiveResponseMapper.Map(new AdaptiveExerciseResult
        {
            Id = 1, AdaptiveExerciseId = 2, Accuracy = 98.75m, Speed = 12345678.91m,
            StartedAt = new DateTime(2026, 11, 6), CompletedAt = new DateTime(2026, 11, 6, 0, 1, 0)
        });
        Assert.Equal(98.75m, result.Accuracy);
        Assert.Equal(12345678.91m, result.Speed);
        Assert.Equal(DateTimeKind.Utc, result.StartedAt.Kind);
        Assert.Equal(DateTimeKind.Utc, result.CompletedAt.Kind);
        var character = AdaptiveResponseMapper.Map(new UserCharacterSkill { Character = "e\u0301" });
        Assert.Null(character.AverageLatencyMs);
        Assert.Null(character.DifficultyScore);
        Assert.Equal(DateTimeKind.Utc, character.UpdatedAt.Kind);
        var combination = AdaptiveResponseMapper.Map(new UserCombinationSkill { Combination = "ї\U0001F642" });
        Assert.Equal("ї\U0001F642", combination.Combination);
        Assert.Null(combination.AverageLatencyMs);
        Assert.Equal(DateTimeKind.Utc, combination.UpdatedAt.Kind);
        var confusion = AdaptiveResponseMapper.Map(new UserCharacterConfusion { ExpectedCharacter = "\U0001F642", ActualCharacter = "e\u0301" });
        Assert.Equal("e\u0301", confusion.ActualCharacter);
        Assert.Equal(DateTimeKind.Utc, confusion.UpdatedAt.Kind);
        var snapshot = AdaptiveResponseMapper.Map(new SkillProfileSnapshot { ProfileData = "[ { \"score\": 1.250 } ]" });
        Assert.Null(snapshot.UserResultId);
        Assert.Equal(JsonValueKind.Array, snapshot.ProfileData.ValueKind);
        Assert.Equal(DateTimeKind.Utc, snapshot.CreatedAt.Kind);
    }
}
