using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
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
using Microsoft.OpenApi.Models;

namespace TouchTupingTrainerBackend.Tests.Integration;

/// <summary>
/// Real HTTP pipeline with Identity bearer tokens and mocked persistence; no database or new test framework.
/// </summary>
public class AdaptiveHttpFixture : IAsyncLifetime
{
    public Mock<ITypingTelemetryRepository> Telemetry { get; } = new(MockBehavior.Strict);
    private WebApplication _app = null!;
    private Uri _address = null!;
    private int _exerciseId = 10;
    private int _resultId = 10;
    private readonly List<AdaptiveExercise> _exercises =
        new() { AdaptiveApiTestData.Exercise(), AdaptiveApiTestData.Exercise("user-b", 2) };
    private readonly List<AdaptiveExerciseResult> _results = new()
    {
        new() { Id = 1, UserId = "user-a", AdaptiveExerciseId = 1, Accuracy = 90m, Speed = 200m },
        new() { Id = 2, UserId = "user-b", AdaptiveExerciseId = 2, Accuracy = 80m, Speed = 100m }
    };

    public async Task InitializeAsync()
    {
        var exercises = new Mock<IAdaptiveExerciseRepository>(MockBehavior.Strict);
        exercises.Setup(r => r.GetAdaptiveExercisesAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync((string userId, int? layoutId) => _exercises
                .Where(e => e.UserId == userId && (layoutId == null || e.LayoutId == layoutId)).ToList());
        exercises.Setup(r => r.GetAdaptiveExerciseByIdAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((string userId, int id) => _exercises.FirstOrDefault(e => e.UserId == userId && e.Id == id));
        exercises.Setup(r => r.GetAdaptiveExerciseByIdAsync("user-a", 500))
            .ThrowsAsync(new InvalidOperationException("Sensitive stored procedure contract details"));
        exercises.Setup(r => r.InsertAdaptiveExerciseAsync(It.IsAny<string>(), It.IsAny<AdaptiveExercise>()))
            .ReturnsAsync((string userId, AdaptiveExercise exercise) =>
            {
                exercise.Id = Interlocked.Increment(ref _exerciseId);
                exercise.UserId = userId;
                exercise.CreatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
                _exercises.Add(exercise);
                return exercise.Id;
            });

        var results = new Mock<IAdaptiveExerciseResultRepository>(MockBehavior.Strict);
        results.Setup(r => r.GetAdaptiveExerciseResultsAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync((string userId, int? id) => _results
                .Where(r => r.UserId == userId && (id == null || r.AdaptiveExerciseId == id)).ToList());
        results.Setup(r => r.InsertAdaptiveExerciseResultAsync(It.IsAny<string>(), It.IsAny<AdaptiveExerciseResult>()))
            .ReturnsAsync((string userId, AdaptiveExerciseResult result) =>
            {
                Assert.Contains(_exercises, e => e.UserId == userId && e.Id == result.AdaptiveExerciseId);
                result.Id = Interlocked.Increment(ref _resultId);
                result.UserId = userId;
                _results.Add(result);
                return result.Id;
            });

        var statistics = new Mock<ISkillStatisticsRepository>(MockBehavior.Strict);
        statistics.Setup(r => r.GetUserCharacterSkillsAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<byte?>()))
            .ReturnsAsync((string userId, int? layoutId, byte? sourceType) => new List<UserCharacterSkill>
            {
                new() { UserId = userId, Character = userId, LayoutId = layoutId ?? 1,
                    SourceType = sourceType ?? 3, UpdatedAt = new DateTime(2026, 11, 6), TotalAttempts = 2 }
            });
        statistics.Setup(r => r.GetUserCombinationSkillsAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<byte?>()))
            .ReturnsAsync((string userId, int? layoutId, byte? sourceType) => new List<UserCombinationSkill>
            {
                new() { UserId = userId, Combination = userId, LayoutId = layoutId ?? 1,
                    SourceType = sourceType ?? 3, UpdatedAt = new DateTime(2026, 11, 6) }
            });
        statistics.Setup(r => r.GetUserCharacterConfusionsAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<byte?>()))
            .ReturnsAsync((string userId, int? layoutId, byte? sourceType) => new List<UserCharacterConfusion>
            {
                new() { UserId = userId, ExpectedCharacter = userId, ActualCharacter = "ї",
                    LayoutId = layoutId ?? 1, SourceType = sourceType ?? 3, UpdatedAt = new DateTime(2026, 11, 6) }
            });
        statistics.Setup(r => r.GetSkillProfileSnapshotsAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync((string userId, int? layoutId) => new List<SkillProfileSnapshot>
            {
                new() { UserId = userId, LayoutId = layoutId ?? 1, ProfileData = "{\"owner\":\"" + userId + "\"}",
                    AlgorithmVersion = "test", CreatedAt = new DateTime(2026, 11, 6) }
            });

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
        builder.Services.AddAuthorization();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddMediatR(options => options.RegisterServicesFromAssembly(typeof(GetUserIdHandler).Assembly));
        builder.Services.AddSingleton(exercises.Object);
        builder.Services.AddSingleton(results.Object);
        builder.Services.AddSingleton(statistics.Object);
        builder.Services.AddSingleton(Telemetry.Object);
        builder.Services.AddControllers().AddApplicationPart(typeof(AdaptiveExercisesController).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(options =>
        {
            options.OperationFilter<AdaptiveSwaggerOperationFilter>();
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer" });
        });
        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.UseSwagger();
        _app.MapControllers();
        await _app.StartAsync();
        _address = new Uri(_app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single());
    }

    internal HttpClient CreateClient(string? userId = "user-a")
    {
        var client = new HttpClient { BaseAddress = _address };
        if (userId is not null)
        {
            var claims = string.IsNullOrEmpty(userId) ? Array.Empty<Claim>()
                : new[] { new Claim(ClaimTypes.NameIdentifier, userId) };
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(
                new ClaimsIdentity(claims, IdentityConstants.BearerScheme)),
                new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(5) },
                IdentityConstants.BearerScheme);
            var options = _app.Services.GetRequiredService<IOptionsMonitor<BearerTokenOptions>>()
                .Get(IdentityConstants.BearerScheme);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
                options.BearerTokenProtector.Protect(ticket));
        }
        return client;
    }

    public async Task DisposeAsync()
    {
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
