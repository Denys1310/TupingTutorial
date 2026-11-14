using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace TouchTupingTrainerBackend.Tests.Integration;

public class AdaptiveApiHttpTest(AdaptiveHttpFixture fixture) : IClassFixture<AdaptiveHttpFixture>
{
    [Theory]
    [InlineData("GET", "/api/adaptive-exercises")]
    [InlineData("GET", "/api/adaptive-exercises/1")]
    [InlineData("POST", "/api/adaptive-exercises")]
    [InlineData("GET", "/api/adaptive-exercises/results")]
    [InlineData("POST", "/api/adaptive-exercises/results")]
    [InlineData("GET", "/api/adaptive-learning/character-skills")]
    [InlineData("GET", "/api/adaptive-learning/combination-skills")]
    [InlineData("GET", "/api/adaptive-learning/character-confusions")]
    [InlineData("GET", "/api/adaptive-learning/profile-snapshots")]
    public async Task EveryEndpoint_ShouldRejectAnonymousAndMissingUserId(string method, string path)
    {
        foreach (var userId in new string?[] { null, "" })
        {
            using var client = fixture.CreateClient(userId);
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            request.Content = method == "POST"
                ? JsonContent.Create(path.EndsWith("results") ? (object)AdaptiveApiTestData.ResultRequest() : AdaptiveApiTestData.ExerciseRequest())
                : null;
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public void AdaptiveControllers_ShouldRequireAuthorizationWithoutAnonymousActions()
    {
        foreach (var type in new[] { typeof(AdaptiveExercisesController), typeof(AdaptiveLearningController) })
        {
            Assert.NotEmpty(type.GetCustomAttributes(typeof(AuthorizeAttribute), true));
            Assert.Empty(type.GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
            Assert.All(type.GetMethods(), method => Assert.Empty(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), true)));
        }
    }

    [Fact]
    public async Task ListAndDetails_ShouldBeScopedToBearerUserAndExposeStructuredJson()
    {
        using var client = fixture.CreateClient();
        var list = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises?layoutId=1&userId=user-b");
        Assert.Contains(list.EnumerateArray(), e => e.GetProperty("id").GetInt32() == 1);
        Assert.DoesNotContain(list.EnumerateArray(), e => e.GetProperty("id").GetInt32() == 2);
        var detail = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises/1");
        Assert.Equal(JsonValueKind.Array, detail.GetProperty("targetCharacters").ValueKind);
        Assert.Equal("ї", detail.GetProperty("targetCharacters")[0].GetString());
        Assert.Equal("\U0001F642", detail.GetProperty("targetCharacters")[1].GetString());
        Assert.Equal(JsonValueKind.Object, detail.GetProperty("generationParameters").ValueKind);
        Assert.EndsWith("Z", detail.GetProperty("createdAt").GetString());
        Assert.False(detail.TryGetProperty("userId", out _));
        using var other = fixture.CreateClient("user-b");
        using var denied = await other.GetAsync("/api/adaptive-exercises/1");
        using var missing = await client.GetAsync("/api/adaptive-exercises/999999");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task EmptyListsAndLiteralResultsRoute_ShouldReturnCollections()
    {
        using var client = fixture.CreateClient();
        var exercises = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises?layoutId=999");
        Assert.Equal(0, exercises.GetArrayLength());
        var results = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises/results?adaptiveExerciseId=999");
        Assert.Equal(0, results.GetArrayLength());
    }

    [Fact]
    public async Task CreateExerciseAndResult_ShouldReturnGeneratedIdsAndResolvableLocations()
    {
        using var client = fixture.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/adaptive-exercises", AdaptiveApiTestData.ExerciseRequest());
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var exerciseId = (await created.Content.ReadFromJsonAsync<CreatedIdResponse>())!.Id;
        Assert.True(exerciseId > 0);
        Assert.NotNull(created.Headers.Location);
        var exercise = await client.GetFromJsonAsync<JsonElement>(created.Headers.Location);
        Assert.Equal(exerciseId, exercise.GetProperty("id").GetInt32());

        using var completed = await client.PostAsJsonAsync("/api/adaptive-exercises/results", AdaptiveApiTestData.ResultRequest(exerciseId));
        Assert.Equal(HttpStatusCode.Created, completed.StatusCode);
        var resultId = (await completed.Content.ReadFromJsonAsync<CreatedIdResponse>())!.Id;
        Assert.NotNull(completed.Headers.Location);
        var history = await client.GetFromJsonAsync<JsonElement>(completed.Headers.Location);
        var result = Assert.Single(history.EnumerateArray(), r => r.GetProperty("id").GetInt32() == resultId);
        Assert.Equal(98.75m, result.GetProperty("accuracy").GetDecimal());
        Assert.Equal(250.25m, result.GetProperty("speed").GetDecimal());
        Assert.EndsWith("Z", result.GetProperty("startedAt").GetString());
    }

    [Theory]
    [InlineData(2)]
    [InlineData(999999)]
    public async Task ResultCreation_ForForeignOrMissingExercise_ShouldReturnNotFound(int id)
    {
        using var client = fixture.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/adaptive-exercises/results", AdaptiveApiTestData.ResultRequest(id));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ResultHistory_ShouldExcludeOtherUsers()
    {
        using var first = fixture.CreateClient();
        using var second = fixture.CreateClient("user-b");
        var firstResults = await first.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises/results");
        var secondResults = await second.GetFromJsonAsync<JsonElement>("/api/adaptive-exercises/results");
        Assert.DoesNotContain(firstResults.EnumerateArray(), r => r.GetProperty("adaptiveExerciseId").GetInt32() == 2);
        Assert.All(secondResults.EnumerateArray(), r => Assert.Equal(2, r.GetProperty("adaptiveExerciseId").GetInt32()));
    }

    [Theory]
    [InlineData("character-skills", "character")]
    [InlineData("combination-skills", "combination")]
    [InlineData("character-confusions", "expectedCharacter")]
    public async Task Statistics_ShouldPropagateUserAndOptionalFilters(string path, string field)
    {
        using var client = fixture.CreateClient("user-b");
        var response = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-learning/" + path + "?layoutId=5&sourceType=2");
        var row = Assert.Single(response.EnumerateArray());
        Assert.Equal("user-b", row.GetProperty(field).GetString());
        Assert.Equal(5, row.GetProperty("layoutId").GetInt32());
        Assert.Equal(2, row.GetProperty("sourceType").GetInt32());
        Assert.EndsWith("Z", row.GetProperty("updatedAt").GetString());
        var unfiltered = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-learning/" + path);
        Assert.Equal(3, unfiltered[0].GetProperty("sourceType").GetInt32());
    }

    [Fact]
    public async Task Snapshots_ShouldReturnStructuredJsonScopedToCurrentUser()
    {
        using var client = fixture.CreateClient();
        var rows = await client.GetFromJsonAsync<JsonElement>("/api/adaptive-learning/profile-snapshots?layoutId=5");
        Assert.Equal("user-a", rows[0].GetProperty("profileData").GetProperty("owner").GetString());
        Assert.Equal(5, rows[0].GetProperty("layoutId").GetInt32());
        Assert.Equal(JsonValueKind.Null, rows[0].GetProperty("userResultId").ValueKind);
    }

    [Theory]
    [InlineData("/api/adaptive-exercises?layoutId=0")]
    [InlineData("/api/adaptive-exercises/-1")]
    [InlineData("/api/adaptive-exercises/results?adaptiveExerciseId=-1")]
    [InlineData("/api/adaptive-learning/character-skills?sourceType=0")]
    [InlineData("/api/adaptive-learning/combination-skills?sourceType=4")]
    [InlineData("/api/adaptive-learning/character-confusions?layoutId=-1")]
    [InlineData("/api/adaptive-learning/profile-snapshots?layoutId=0")]
    public async Task InvalidFilters_ShouldReturnBadRequest(string path)
    {
        using var client = fixture.CreateClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("layout")]
    [InlineData("strategy")]
    [InlineData("jsonScalar")]
    [InlineData("missingJson")]
    public async Task InvalidExercise_ShouldReturnValidationProblem(string invalid)
    {
        var input = AdaptiveApiTestData.ExerciseRequest();
        switch (invalid)
        {
            case "layout": input.LayoutId = 0; break;
            case "strategy": input.Strategy = new string('x', 51); break;
            case "jsonScalar": input.GenerationParameters = JsonSerializer.Deserialize<JsonElement>("true"); break;
            case "missingJson": input.TargetCharacters = JsonSerializer.Deserialize<JsonElement>("null"); break;
        }
        using var client = fixture.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/adaptive-exercises", input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("errors", out _));
    }

    [Theory]
    [InlineData("precision")]
    [InlineData("utc")]
    [InlineData("order")]
    [InlineData("negative")]
    [InlineData("overflow")]
    public async Task InvalidResult_ShouldReturnBadRequest(string invalid)
    {
        var input = AdaptiveApiTestData.ResultRequest();
        switch (invalid)
        {
            case "precision": input.Accuracy = 98.751m; break;
            case "utc": input.StartedAt = DateTime.SpecifyKind(input.StartedAt, DateTimeKind.Unspecified); break;
            case "order": input.CompletedAt = input.StartedAt.AddSeconds(-1); break;
            case "negative": input.Speed = -1; break;
            case "overflow": input.Speed = 100000000m; break;
        }
        using var client = fixture.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/adaptive-exercises/results", input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/adaptive-exercises", "{\"layoutId\":1,\"userId\":\"user-b\"}")]
    [InlineData("/api/adaptive-exercises", "{\"layoutId\":1,\"targetCharacters\":\"[]\"}")]
    [InlineData("/api/adaptive-exercises", "{invalid-json")]
    [InlineData("/api/adaptive-exercises/results", "{\"adaptiveExerciseId\":1,\"speed\":2}")]
    public async Task InvalidJsonAndClientIdentity_ShouldReturnBadRequest(string path, string json)
    {
        using var client = fixture.CreateClient();
        using var response = await client.PostAsync(path, new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PersistenceFailure_ShouldNotExposeInternalDetails()
    {
        using var client = fixture.CreateClient();
        using var response = await client.GetAsync("/api/adaptive-exercises/500");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Sensitive", body);
        Assert.DoesNotContain("procedure", body);
    }

    [Fact]
    public async Task Swagger_ShouldExposeAllAdaptiveOperationsAndBearerSecurity()
    {
        using var client = fixture.CreateClient(null);
        var document = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var operationCount = 0;
        foreach (var path in document.GetProperty("paths").EnumerateObject().Where(p => p.Name.StartsWith("/api/adaptive-")))
        {
            foreach (var operation in path.Value.EnumerateObject())
            {
                Assert.Equal(1, operation.Value.GetProperty("security").GetArrayLength());
                operationCount++;
            }
        }
        Assert.Equal(12, operationCount);
    }
}
