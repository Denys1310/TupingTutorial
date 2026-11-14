using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TouchTupingTrainerBackend.Tests.Integration;

public sealed class AdaptiveBatchHttpTest : IAsyncLifetime
{
    private readonly AdaptiveBatchScenario scenario = new();
    private WebApplication app = null!;
    private Uri address = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 0));
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
        builder.Services.AddAuthorization(); builder.Services.AddHttpContextAccessor();
        builder.Services.AddMediatR(o => o.RegisterServicesFromAssembly(typeof(GetUserIdHandler).Assembly));
        builder.Services.AddSingleton(scenario.Inputs);
        builder.Services.AddSingleton(scenario.Batches);
        builder.Services.AddSingleton(scenario.Service);
        builder.Services.AddControllers().AddApplicationPart(typeof(AdaptiveBatchesController).Assembly);
        app = builder.Build(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers();
        await app.StartAsync();
        address = new(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single());
    }

    private HttpClient Client(string? user = "owner")
    {
        var client = new HttpClient { BaseAddress = address };
        if (user is not null)
        {
            var claims = user.Length == 0 ? Array.Empty<Claim>() : new[] { new Claim(ClaimTypes.NameIdentifier, user) };
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, IdentityConstants.BearerScheme)),
                new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(5) }, IdentityConstants.BearerScheme);
            var options = app.Services.GetRequiredService<IOptionsMonitor<BearerTokenOptions>>().Get(IdentityConstants.BearerScheme);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.BearerTokenProtector.Protect(ticket));
        }
        return client;
    }

    [Theory]
    [InlineData("GET", "/api/adaptive-batches/eligibility")]
    [InlineData("POST", "/api/adaptive-batches")]
    [InlineData("GET", "/api/adaptive-batches/11111111-1111-1111-1111-111111111111")]
    public async Task AnonymousAndMissingIdentityAreRejected(string method, string path)
    {
        foreach (var user in new string?[] { null, "" })
        {
            using var client = Client(user); using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method == "POST") request.Content = JsonContent.Create(new { layoutId = 2 });
            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        Assert.Equal(0, scenario.Http.Calls); Assert.Equal(0, scenario.InsertCalls);
    }

    [Fact]
    public async Task AuthenticatedFullWorkflowCreatesAndRetrievesOwnedBatch()
    {
        using var client = Client();
        var eligibility = await client.GetFromJsonAsync<AdaptiveEligibility>("/api/adaptive-batches/eligibility");
        Assert.True(eligibility!.IsEligible); Assert.Equal(9, eligibility.CompletedLessons);
        using var created = await client.PostAsJsonAsync("/api/adaptive-batches", new { layoutId = 2 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var batch = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = batch.GetProperty("batchId").GetGuid();
        Assert.Equal(4, batch.GetProperty("exercises").GetArrayLength());
        Assert.Equal(2, batch.GetProperty("layoutId").GetInt32());
        Assert.DoesNotContain("userId", batch.GetRawText());
        Assert.Equal(new[] { 1, 2, 3, 4 }, batch.GetProperty("exercises").EnumerateArray().Select(e => e.GetProperty("order").GetInt32()));
        Assert.NotNull(created.Headers.Location);
        using var found = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var retrieved = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, retrieved.GetProperty("batchId").GetGuid());
        using var other = Client("other");
        using var denied = await other.GetAsync($"/api/adaptive-batches/{id}?userId=owner");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(1, scenario.Http.Calls); Assert.Equal(1, scenario.InsertCalls);
    }

    [Theory]
    [InlineData("invalidLayout", 400, 0)]
    [InlineData("unknownLayout", 400, 0)]
    [InlineData("policy", 503, 0)]
    [InlineData("ineligible", 403, 0)]
    [InlineData("evidence", 422, 0)]
    [InlineData("provider", 503, 1)]
    [InlineData("validation", 502, 1)]
    [InlineData("persistence", 503, 1)]
    public async Task FailuresAreSafeAndDoNotRetry(string failure, int status, int calls)
    {
        var layout = 2;
        switch (failure)
        {
            case "invalidLayout": layout = 0; break;
            case "unknownLayout": scenario.LayoutExists = false; break;
            case "policy": scenario.Policies.Layouts.Clear(); break;
            case "ineligible": scenario.Lessons = 8; scenario.Tests = 2; break;
            case "evidence": scenario.Observations = 1; break;
            case "provider": scenario.Http.Status = HttpStatusCode.Unauthorized; break;
            case "validation": scenario.Http.Invalid = true; break;
            case "persistence": scenario.FailPersistence = true; break;
        }
        using var client = Client();
        using var response = await client.PostAsJsonAsync("/api/adaptive-batches", new { layoutId = layout });
        Assert.Equal(status, (int)response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("fake-test-key", text); Assert.DoesNotContain("Exception", text);
        Assert.DoesNotContain("bad!", text); Assert.DoesNotContain("stackTrace", text);
        Assert.Equal(calls, scenario.Http.Calls); Assert.Empty(scenario.Saved);
    }

    [Theory]
    [InlineData("userId", "other")]
    [InlineData("language", "uk")]
    [InlineData("targetCharacters", "x")]
    public async Task ClientCannotOverrideServerPolicy(string property, string value)
    {
        using var client = Client();
        using var response = await client.PostAsJsonAsync("/api/adaptive-batches",
            new Dictionary<string, object> { ["layoutId"] = 2, [property] = value });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Equal(0, scenario.Http.Calls);
    }

    public async Task DisposeAsync() { await app.StopAsync(); await app.DisposeAsync(); scenario.Dispose(); }
}
