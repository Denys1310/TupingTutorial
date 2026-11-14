using System.Net;
using System.Text.Json;
using TouchTupingTrainerBackend.Tests.Integration;

namespace TouchTupingTrainerBackend.Tests.Services;

public class AdaptiveGenerationServiceTest
{
    [Theory]
    [InlineData(9, 0)]
    [InlineData(0, 3)]
    public async Task CompleteWorkflowUsesRebuiltLayoutProfileAndOneProviderCall(int lessons, int tests)
    {
        using var f = new AdaptiveBatchScenario { Lessons = lessons, Tests = tests };
        var batch = await f.Service.GenerateAsync("owner", 2);
        Assert.NotEqual(Guid.Empty, batch.BatchId);
        Assert.Equal(2, batch.LayoutId);
        Assert.Equal(new[] { 1, 2, 3, 4 }, batch.Exercises.Select(e => e.Order));
        Assert.Equal(Enum.GetValues<AdaptationExerciseType>(), batch.Exercises.Select(e => e.Type));
        Assert.All(batch.Exercises, e => { Assert.Equal("owner", e.Exercise.UserId); Assert.Equal(2, e.Exercise.LayoutId); });
        Assert.Equal(1, f.Http.Calls); Assert.Equal(1, f.InsertCalls);
        using var input = JsonDocument.Parse(f.Http.Input!);
        Assert.Equal("en", input.RootElement.GetProperty("language").GetString());
        Assert.Equal("a", Assert.Single(input.RootElement.GetProperty("targetCharacters").EnumerateArray()).GetString());
        Assert.Equal("ab", Assert.Single(input.RootElement.GetProperty("targetBigrams").EnumerateArray()).GetString());
        Assert.NotNull(await f.Batches.GetAsync("owner", batch.BatchId));
        Assert.Null(await f.Batches.GetAsync("other", batch.BatchId));
        Assert.Null(await f.Batches.GetAsync("owner", Guid.NewGuid()));
        f.Telemetry.Verify(t => t.GetRegularTypingTelemetryBatchAsync("owner", 2, 0, 100, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Theory]
    [InlineData(8, 2, false)]
    [InlineData(9, 0, true)]
    [InlineData(0, 3, true)]
    public void EligibilityUsesApprovedThresholds(int lessons, int tests, bool eligible) =>
        Assert.Equal(eligible, new AdaptiveEligibility(lessons, tests).IsEligible);

    [Theory]
    [InlineData("layout", AdaptiveGenerationFailure.InvalidLayout)]
    [InlineData("policy", AdaptiveGenerationFailure.MissingLayoutPolicy)]
    [InlineData("alphabet", AdaptiveGenerationFailure.MissingLayoutPolicy)]
    [InlineData("whitespace", AdaptiveGenerationFailure.MissingLayoutPolicy)]
    [InlineData("duplicate", AdaptiveGenerationFailure.MissingLayoutPolicy)]
    [InlineData("ineligible", AdaptiveGenerationFailure.Ineligible)]
    [InlineData("evidence", AdaptiveGenerationFailure.InsufficientEvidence)]
    [InlineData("empty", AdaptiveGenerationFailure.InsufficientEvidence)]
    [InlineData("noerrors", AdaptiveGenerationFailure.NoProblematicTargets)]
    public async Task PreconditionsNeverCallProviderOrPersist(string reason, AdaptiveGenerationFailure expected)
    {
        using var f = new AdaptiveBatchScenario();
        switch (reason)
        {
            case "layout": f.LayoutExists = false; break;
            case "policy": f.Policies.Layouts.Clear(); break;
            case "alphabet": f.Policies.Layouts[2].AllowedCharacters = "abc "; break;
            case "whitespace": f.Policies.Layouts[2].AllowedCharacters = "ab\t"; break;
            case "duplicate": f.Policies.Layouts[2].AllowedCharacters = "aab "; break;
            case "ineligible": f.Lessons = 8; f.Tests = 2; break;
            case "evidence": f.Observations = 1; break;
            case "empty": f.Observations = 0; break;
            case "noerrors": f.NoErrors = true; break;
        }
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(expected, error.Failure); Assert.Equal(0, f.Http.Calls); Assert.Equal(0, f.InsertCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectedProviderResponsesDoNotPersistOrRetry(bool malformed)
    {
        using var f = new AdaptiveBatchScenario(); f.Http.Invalid = !malformed; f.Http.Malformed = malformed;
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(malformed ? BatchGenerationFailure.InvalidJson : BatchGenerationFailure.ValidationFailed, error.Failure);
        Assert.Equal(1, f.Http.Calls); Assert.Equal(0, f.InsertCalls);
    }

    [Fact]
    public async Task ProviderFailureDoesNotPersistOrRetry()
    {
        using var f = new AdaptiveBatchScenario(); f.Http.Status = HttpStatusCode.TooManyRequests;
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(BatchGenerationFailure.RateLimited, error.Failure);
        Assert.Equal(1, f.Http.Calls); Assert.Equal(0, f.InsertCalls);
    }

    [Fact]
    public async Task PersistenceFailureDoesNotRegenerate()
    {
        using var f = new AdaptiveBatchScenario { FailPersistence = true };
        await Assert.ThrowsAsync<AdaptiveBatchScenario.FakeDatabaseException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(1, f.Http.Calls); Assert.Equal(1, f.InsertCalls); Assert.Empty(f.Saved);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationNeverPersists(bool duringProvider)
    {
        using var f = new AdaptiveBatchScenario(); using var cancellation = new CancellationTokenSource();
        if (duringProvider) f.Http.OnSend = _ => cancellation.Cancel(); else cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Service.GenerateAsync("owner", 2, cancellation.Token));
        Assert.Equal(duringProvider ? 1 : 0, f.Http.Calls); Assert.Equal(0, f.InsertCalls);
        if (duringProvider) Assert.Equal(cancellation.Token, f.LastSqlToken);
    }

    [Fact]
    public async Task AlternateGeneratorCannotBypassValidation()
    {
        using var f = new AdaptiveBatchScenario();
        var generator = new Mock<IBatchExerciseGenerator>(MockBehavior.Strict);
        generator.Setup(g => g.GenerateAsync(It.IsAny<BatchGenerationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BatchGenerationResponse("1", []));
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.WithGenerator(generator.Object).GenerateAsync("owner", 2));
        Assert.Equal(AdaptiveGenerationFailure.InvalidGeneratedBatch, error.Failure);
        generator.Verify(g => g.GenerateAsync(It.IsAny<BatchGenerationRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(0, f.InsertCalls);
    }

    [Fact]
    public async Task RebuiltSnapshotMustHaveCorrectOwnerLayoutAndVersion()
    {
        using var f = new AdaptiveBatchScenario();
        f.Statistics.Setup(s => s.GetSkillProfileSnapshotsAsync("owner", 2))
            .ReturnsAsync(() => f.Snapshots.Count == 0 ? new List<SkillProfileSnapshot>() :
                new List<SkillProfileSnapshot> { new() { Id = 1, UserId = "other", LayoutId = 3, AlgorithmVersion = "1", ProfileData = "{}" } });
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(AdaptiveGenerationFailure.InvalidProfile, error.Failure);
        Assert.Equal(0, f.Http.Calls); Assert.Equal(0, f.InsertCalls);
    }

    [Fact]
    public async Task SeparateAttemptsProduceSeparateBatchIdentifiers()
    {
        using var f = new AdaptiveBatchScenario();
        var one = await f.Service.GenerateAsync("owner", 2);
        f.SessionCompletedAt = DateTime.UtcNow.AddMinutes(1);
        var two = await f.Service.GenerateAsync("owner", 2);
        Assert.NotEqual(one.BatchId, two.BatchId); Assert.Equal(2, f.Http.Calls); Assert.Equal(2, f.Saved.Count);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(0, 10)]
    [InlineData(1, 1)]
    [InlineData(1, 0)]
    public async Task SubsequentGenerationRequiresSufficientStrictlyPostCutoffEvidence(int seconds, int observations)
    {
        using var f = new AdaptiveBatchScenario();
        var first = await f.Service.GenerateAsync("owner", 2);
        var saved = f.Saved[first.BatchId].Copy();
        var snapshot = Assert.Single(f.Snapshots).ProfileData;
        var cutoff = f.Saved[first.BatchId].Rows.Cast<System.Data.DataRow>().Min(r => (DateTime)r["CreatedAt"]);
        f.SessionCompletedAt = cutoff.AddSeconds(seconds);
        f.Observations = observations;
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(AdaptiveGenerationFailure.InsufficientEvidence, error.Failure);
        Assert.Equal(1, f.Http.Calls);
        Assert.Equal(1, f.InsertCalls);
        Assert.Equal(snapshot, Assert.Single(f.Snapshots).ProfileData);
        Assert.Equal(saved.Rows.Cast<System.Data.DataRow>().SelectMany(r => r.ItemArray),
            f.Saved[first.BatchId].Rows.Cast<System.Data.DataRow>().SelectMany(r => r.ItemArray));
        f.Statistics.Verify(s => s.ReplaceRegularSkillProfileAsync(It.IsAny<string>(), It.IsAny<int>(),
            It.IsAny<AggregatedSkillProfile>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PostCutoffEvidenceOverridesHistoricalSnapshotWithoutReplacingIt()
    {
        using var f = new AdaptiveBatchScenario();
        await f.Service.GenerateAsync("owner", 2);
        var snapshot = Assert.Single(f.Snapshots).ProfileData;
        f.SessionCompletedAt = DateTime.UtcNow.AddMinutes(1);
        f.NoErrors = true;
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(AdaptiveGenerationFailure.NoProblematicTargets, error.Failure);
        Assert.Equal(snapshot, Assert.Single(f.Snapshots).ProfileData);
        Assert.Equal(1, f.Http.Calls);
    }

    [Fact]
    public async Task OtherUsersAndLayoutsDoNotApplyTheirCutoffs()
    {
        using var f = new AdaptiveBatchScenario();
        var first = await f.Service.GenerateAsync("owner", 2);
        var otherLayout = f.Saved[first.BatchId].Copy();
        foreach (System.Data.DataRow row in otherLayout.Rows) row["LayoutId"] = 3;
        f.Saved.Clear(); f.Saved.Add(first.BatchId, otherLayout);
        await f.Service.GenerateAsync("owner", 2);
        await f.Service.GenerateAsync("other", 2);
        Assert.Equal(3, f.Http.Calls);
    }

    [Fact]
    public async Task LatestBatchWinsEvenWhenCreatedOnlyOneMillisecondLater()
    {
        using var f = new AdaptiveBatchScenario();
        var batch = await f.Service.GenerateAsync("owner", 2);
        var older = f.Saved[batch.BatchId];
        var newer = older.Copy();
        var cutoff = DateTime.UtcNow;
        foreach (System.Data.DataRow row in older.Rows) row["CreatedAt"] = cutoff.AddMilliseconds(-1);
        foreach (System.Data.DataRow row in newer.Rows) row["CreatedAt"] = cutoff;
        f.Saved.Add(Guid.NewGuid(), newer);
        f.SessionCompletedAt = cutoff;
        var error = await Assert.ThrowsAsync<AdaptiveGenerationException>(() => f.Service.GenerateAsync("owner", 2));
        Assert.Equal(AdaptiveGenerationFailure.InsufficientEvidence, error.Failure);
        Assert.Equal(1, f.Http.Calls);
    }
}
