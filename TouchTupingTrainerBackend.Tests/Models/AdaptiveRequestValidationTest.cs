using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Models;

public class AdaptiveRequestValidationTest
{
    private static bool IsValid(object request) => Validator.TryValidateObject(request,
        new ValidationContext(request), new List<ValidationResult>(), true);

    [Fact]
    public void ValidCreationRequests_ShouldPass()
    {
        Assert.True(IsValid(AdaptiveApiTestData.ExerciseRequest()));
        Assert.True(IsValid(AdaptiveApiTestData.ResultRequest()));
    }

    [Theory]
    [InlineData("layout")]
    [InlineData("studySet")]
    [InlineData("strategy")]
    [InlineData("version")]
    [InlineData("characters")]
    [InlineData("combinations")]
    [InlineData("parameters")]
    public void InvalidExercise_ShouldFail(string field)
    {
        var request = AdaptiveApiTestData.ExerciseRequest();
        switch (field)
        {
            case "layout": request.LayoutId = 0; break;
            case "studySet": request.StudySet = " "; break;
            case "strategy": request.Strategy = new string('x', 51); break;
            case "version": request.StrategyVersion = new string('x', 31); break;
            case "characters": request.TargetCharacters = default; break;
            case "combinations": request.TargetCombinations = JsonSerializer.Deserialize<JsonElement>("null"); break;
            case "parameters": request.GenerationParameters = JsonSerializer.Deserialize<JsonElement>("42"); break;
        }
        Assert.False(IsValid(request));
    }

    [Theory]
    [InlineData("id")]
    [InlineData("accuracyNegative")]
    [InlineData("accuracyHigh")]
    [InlineData("accuracyPrecision")]
    [InlineData("speedNegative")]
    [InlineData("speedOverflow")]
    [InlineData("speedPrecision")]
    [InlineData("startMissing")]
    [InlineData("endMissing")]
    [InlineData("startUnspecified")]
    [InlineData("endLocal")]
    [InlineData("order")]
    [InlineData("startPrecision")]
    [InlineData("endPrecision")]
    public void InvalidResult_ShouldFail(string field)
    {
        var request = AdaptiveApiTestData.ResultRequest();
        switch (field)
        {
            case "id": request.AdaptiveExerciseId = 0; break;
            case "accuracyNegative": request.Accuracy = -0.01m; break;
            case "accuracyHigh": request.Accuracy = 100.01m; break;
            case "accuracyPrecision": request.Accuracy = 98.751m; break;
            case "speedNegative": request.Speed = -0.01m; break;
            case "speedOverflow": request.Speed = 100000000m; break;
            case "speedPrecision": request.Speed = 250.251m; break;
            case "startMissing": request.StartedAt = default; break;
            case "endMissing": request.CompletedAt = default; break;
            case "startUnspecified": request.StartedAt = DateTime.SpecifyKind(request.StartedAt, DateTimeKind.Unspecified); break;
            case "endLocal": request.CompletedAt = DateTime.SpecifyKind(request.CompletedAt, DateTimeKind.Local); break;
            case "order": request.CompletedAt = request.StartedAt.AddSeconds(-1); break;
            case "startPrecision": request.StartedAt = request.StartedAt.AddTicks(1); break;
            case "endPrecision": request.CompletedAt = request.CompletedAt.AddTicks(1); break;
        }
        Assert.False(IsValid(request));
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(1, 1, true)]
    [InlineData(1, 2, true)]
    [InlineData(1, 3, true)]
    [InlineData(0, null, false)]
    [InlineData(-1, null, false)]
    [InlineData(null, 0, false)]
    [InlineData(null, 4, false)]
    public void SkillFilters_ShouldValidateSupportedValues(int? layoutId, int? sourceType, bool valid)
    {
        Assert.Equal(valid, IsValid(new SkillStatisticsRequest { LayoutId = layoutId, SourceType = (byte?)sourceType }));
    }

    [Fact]
    public void BoundaryValues_ShouldPassWithoutRounding()
    {
        var request = AdaptiveApiTestData.ResultRequest();
        request.Accuracy = 0m;
        request.Speed = 99999999.99m;
        request.CompletedAt = request.StartedAt;
        Assert.True(IsValid(request));
        request.Accuracy = 100m;
        request.Speed = 0m;
        Assert.True(IsValid(request));
    }
}
