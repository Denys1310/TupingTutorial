using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using TouchTupingTrainerBackend.Tests.MediatorHandlers;
using TouchTupingTrainerBackend.Tests.Controllers;

namespace TouchTupingTrainerBackend.Tests.Integration;

public class TypingTelemetryHttpTest(AdaptiveHttpFixture fixture) : IClassFixture<AdaptiveHttpFixture>
{
    private const string Sessions = "/api/typing-telemetry/sessions";

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/events")]
    [InlineData("POST", "")]
    [InlineData("POST", "/events")]
    public async Task AllEndpoints_RequireBearerIdentity(string method, string suffix)
    {
        foreach (var identity in new string?[] { null, "" })
        {
            using var client = fixture.CreateClient(identity);
            using var request = new HttpRequestMessage(new HttpMethod(method),
                Sessions + (method == "POST" && suffix == "" ? "" : "/1" + suffix));
            if (method == "POST") request.Content = suffix == ""
                ? JsonContent.Create(TypingTelemetryHandlersTest.Session())
                : JsonContent.Create(new TypingEventsInsertRequest { Events = new() { new() } });
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreateAndRetrieve_BothResultSourcesPropagateIdentityAndPreserveData(bool adaptive)
    {
        var input = TypingTelemetryHandlersTest.Session();
        if (adaptive) { input.UserResultId = null; input.AdaptiveExerciseResultId = 2; }
        fixture.Telemetry.Setup(r => r.InsertTypingSessionContextAsync("user-a", It.Is<TypingSessionContextCreateRequest>(s =>
            s.UserResultId == input.UserResultId && s.AdaptiveExerciseResultId == input.AdaptiveExerciseResultId)))
            .ReturnsAsync(42);
        fixture.Telemetry.Setup(r => r.GetTypingSessionContextByIdAsync("user-a", 42)).ReturnsAsync(new TypingSessionContext
        {
            Id = 42, UserResultId = input.UserResultId, AdaptiveExerciseResultId = input.AdaptiveExerciseResultId,
            LayoutId = input.LayoutId, TextSnapshot = input.TextSnapshot, StartedAt = input.StartedAt,
            CompletedAt = input.CompletedAt, DurationMs = input.DurationMs
        });
        using var client = fixture.CreateClient();
        using var created = await client.PostAsJsonAsync(Sessions, input);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(42, (await created.Content.ReadFromJsonAsync<CreatedIdResponse>())!.Id);
        Assert.NotNull(created.Headers.Location);
        var session = await client.GetFromJsonAsync<TypingSessionContext>(created.Headers.Location);
        Assert.Equal(input.UserResultId, session!.UserResultId);
        Assert.Equal(input.AdaptiveExerciseResultId, session.AdaptiveExerciseResultId);
        Assert.Equal("ї😀", session.TextSnapshot);
    }

    [Fact]
    public async Task Batch_ReturnsActualCountAndEventsInProcedureOrder()
    {
        fixture.Telemetry.Setup(r => r.InsertTypingEventsAsync("user-a", 42,
            It.Is<IReadOnlyCollection<TypingEventCreateRequest>>(e => e.Count == 2 && e.First().ActualCharacter == "ї😀")))
            .ReturnsAsync(2);
        fixture.Telemetry.Setup(r => r.GetTypingEventsBySessionIdAsync("user-a", 42)).ReturnsAsync(new List<TypingEvent>
        {
            new() { Id = 20, SequenceNumber = 0, ActualCharacter = "ї😀", ElapsedMs = 1 },
            new() { Id = 10, SequenceNumber = 2, ActualCharacter = null, ElapsedMs = 2 }
        });
        using var client = fixture.CreateClient();
        using var saved = await client.PostAsJsonAsync(Sessions + "/42/events", new TypingEventsInsertRequest { Events = new()
        {
            new() { SequenceNumber = 0, ActualCharacter = "ї😀", ElapsedMs = 1 },
            new() { SequenceNumber = 2, EventType = 1, ElapsedMs = 2 }
        } });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(2, (await saved.Content.ReadFromJsonAsync<TypingEventsInsertedResponse>())!.InsertedCount);
        var events = await client.GetFromJsonAsync<List<TypingEvent>>(Sessions + "/42/events");
        Assert.NotNull(events);
        Assert.Equal(new[] { 0, 2 }, events.Select(e => e.SequenceNumber));
        Assert.Equal("ї😀", events[0].ActualCharacter);
        Assert.Null(events[1].ActualCharacter);
    }

    [Fact]
    public async Task MissingAndForeignSessions_ReturnNotFoundOrEmptyWithoutLeakingIdentity()
    {
        fixture.Telemetry.Setup(r => r.GetTypingSessionContextByIdAsync("user-b", 42)).ReturnsAsync((TypingSessionContext?)null);
        fixture.Telemetry.Setup(r => r.GetTypingEventsBySessionIdAsync("user-b", 42)).ReturnsAsync(new List<TypingEvent>());
        fixture.Telemetry.Setup(r => r.GetTypingSessionContextByIdAsync("user-b", 999)).ReturnsAsync((TypingSessionContext?)null);
        fixture.Telemetry.Setup(r => r.GetTypingEventsBySessionIdAsync("user-b", 999)).ReturnsAsync(new List<TypingEvent>());
        using var client = fixture.CreateClient("user-b");
        foreach (var id in new[] { 42, 999 })
        {
            using var response = await client.GetAsync(Sessions + $"/{id}?userId=user-a");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Empty((await client.GetFromJsonAsync<List<TypingEvent>>(Sessions + $"/{id}/events?userId=user-a"))!);
        }
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("duplicate")]
    [InlineData("position")]
    [InlineData("type")]
    [InlineData("elapsed")]
    [InlineData("regression")]
    [InlineData("nullItem")]
    public async Task InvalidBatches_ReturnBadRequestBeforePersistence(string invalid)
    {
        var input = new TypingEventsInsertRequest { Events = new() { new() } };
        switch (invalid)
        {
            case "empty": input.Events.Clear(); break;
            case "duplicate": input.Events.Add(new()); break;
            case "position": input.Events[0].Position = -1; break;
            case "type": input.Events[0].EventType = 3; break;
            case "elapsed": input.Events[0].ElapsedMs = -1; break;
            case "regression": input.Events[0].ElapsedMs = 2; input.Events.Add(new() { SequenceNumber = 1, ElapsedMs = 1 }); break;
            case "nullItem": input.Events.Add(null!); break;
        }
        var calls = fixture.Telemetry.Invocations.Count;
        using var client = fixture.CreateClient();
        using var response = await client.PostAsJsonAsync(Sessions + "/1/events", input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(calls, fixture.Telemetry.Invocations.Count);
    }

    [Theory]
    [InlineData("both")]
    [InlineData("neither")]
    [InlineData("utc")]
    [InlineData("precision")]
    [InlineData("layout")]
    public async Task InvalidSessions_ReturnBadRequest(string invalid)
    {
        var input = TypingTelemetryHandlersTest.Session();
        switch (invalid)
        {
            case "both": input.AdaptiveExerciseResultId = 2; break;
            case "neither": input.UserResultId = null; break;
            case "utc": input.StartedAt = DateTime.SpecifyKind(input.StartedAt, DateTimeKind.Unspecified); break;
            case "precision": input.StartedAt = input.StartedAt.AddTicks(1); break;
            case "layout": input.LayoutId = 0; break;
        }
        var calls = fixture.Telemetry.Invocations.Count;
        using var client = fixture.CreateClient();
        using var response = await client.PostAsJsonAsync(Sessions, input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(calls, fixture.Telemetry.Invocations.Count);
    }

    [Theory]
    [InlineData("/0")]
    [InlineData("/-1/events")]
    public async Task InvalidRoutes_ReturnBadRequest(string path)
    {
        using var client = fixture.CreateClient();
        using var response = await client.GetAsync(Sessions + path);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("", "{\"userId\":\"user-b\"}")]
    [InlineData("/1/events", "{\"events\":[{}]}")]
    [InlineData("/1/events", "{\"events\":\"[]\"}")]
    [InlineData("/1/events", "{\"events\":[{\"sequenceNumber\":0,\"position\":0,\"eventType\":0,\"elapsedMs\":0,\"userId\":\"user-b\"}]}")]
    public async Task InvalidJsonOrClientIdentity_ReturnBadRequest(string suffix, string json)
    {
        using var client = fixture.CreateClient();
        using var response = await client.PostAsync(Sessions + suffix, new StringContent(json, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PersistenceFailures_AreSanitized()
    {
        fixture.Telemetry.Setup(r => r.GetTypingSessionContextByIdAsync("user-a", 500))
            .ThrowsAsync(new InvalidOperationException("Sensitive SQL contract"));
        using var client = fixture.CreateClient();
        using var response = await client.GetAsync(Sessions + "/500");
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("Sensitive", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ForeignResultCreation_IsRejectedWithoutExposingSql(bool adaptive)
    {
        fixture.Telemetry.Setup(r => r.InsertTypingSessionContextAsync("user-b", It.IsAny<TypingSessionContextCreateRequest>()))
            .ThrowsAsync(TypingTelemetryExceptionFilterTest.SqlFailure(50000));
        var input = TypingTelemetryHandlersTest.Session();
        if (adaptive) { input.UserResultId = null; input.AdaptiveExerciseResultId = 2; }
        using var client = fixture.CreateClient("user-b");
        using var response = await client.PostAsJsonAsync(Sessions, input);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Sensitive", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ForeignSessionWrite_IsRejectedAndOwnedEmptySessionReturnsEmpty()
    {
        fixture.Telemetry.Setup(r => r.InsertTypingEventsAsync("user-b", 42, It.IsAny<IReadOnlyCollection<TypingEventCreateRequest>>()))
            .ThrowsAsync(TypingTelemetryExceptionFilterTest.SqlFailure(50000));
        fixture.Telemetry.Setup(r => r.GetTypingEventsBySessionIdAsync("user-b", 88)).ReturnsAsync(new List<TypingEvent>());
        using var client = fixture.CreateClient("user-b");
        using var response = await client.PostAsJsonAsync(Sessions + "/42/events", new TypingEventsInsertRequest { Events = new() { new() } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Sensitive", await response.Content.ReadAsStringAsync());
        Assert.Empty((await client.GetFromJsonAsync<List<TypingEvent>>(Sessions + "/88/events"))!);
    }

    [Fact]
    public async Task SwaggerAndAuthorization_ExposeAllFourSecuredOperations()
    {
        var type = typeof(TypingTelemetryController);
        Assert.NotEmpty(type.GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.All(type.GetMethods(), method => Assert.Empty(method.GetCustomAttributes(typeof(AllowAnonymousAttribute), true)));
        using var client = fixture.CreateClient(null);
        var json = await client.GetFromJsonAsync<JsonElement>("/swagger/v1/swagger.json");
        var operations = json.GetProperty("paths").EnumerateObject().Where(p => p.Name.StartsWith(Sessions))
            .SelectMany(p => p.Value.EnumerateObject()).ToList();
        Assert.Equal(4, operations.Count);
        Assert.All(operations, operation => Assert.True(operation.Value.GetProperty("security")[0].TryGetProperty("Bearer", out _)));
    }
}
