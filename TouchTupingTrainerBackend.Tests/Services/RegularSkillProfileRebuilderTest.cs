using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Services;

public class RegularSkillProfileRebuilderTest
{
    [Fact]
    public async Task GenerationProfileFiltersCompletionTimeWithoutReadingOrWritingHistoricalStatistics()
    {
        var cutoff = new DateTime(2026, 11, 11, 0, 0, 1);
        var old = Session(1, text: "aa"); old.Session.CompletedAt = cutoff.AddTicks(-1);
        var equal = Session(2, text: "aa"); equal.Session.CompletedAt = cutoff;
        var fresh = Session(3, type: 1, text: "bb"); fresh.Session.CompletedAt = cutoff.AddTicks(1);
        var page = Page(old, equal, fresh);
        var before = JsonSerializer.Serialize(page);
        var f = new Fixture(page, page);
        var profile = await f.Service.BuildAfterAsync("user", 3, cutoff);
        Assert.Equal(1, profile.ContributingSessionCount);
        var source = Assert.Single(profile.Sources);
        Assert.Equal(1, source.ResultType);
        Assert.Equal("b", Assert.Single(source.Characters).Character);
        Assert.Equal(before, JsonSerializer.Serialize(page));
        f.Statistics.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerationProfileContinuesPastFullPageOfExcludedHistory()
    {
        var cutoff = new DateTime(2026, 11, 12);
        var old = Page(Enumerable.Range(1, 100).Select(i => Session(i)).ToArray());
        var fresh = Session(101); fresh.Session.CompletedAt = cutoff.AddSeconds(1);
        var last = Page(fresh);
        var f = new Fixture(old, last, old, last);
        var profile = await f.Service.BuildAfterAsync("user", 3, cutoff);
        Assert.Equal(1, profile.ContributingSessionCount);
        Assert.Equal(new[] { 0, 100, 0, 100 }, f.Cursors);
        f.Statistics.VerifyNoOtherCalls();
    }

    private static RegularTypingSessionTelemetry Session(int id = 1, byte type = 0, string text = "ab", bool error = true)
    {
        var input = new RegularTypingSessionTelemetry
        {
            ResultType = type,
            Session = new TypingSessionContext { Id = id, UserResultId = id + 10, LayoutId = 3,
                StartedAt = new DateTime(2026, 11, 11), CompletedAt = new DateTime(2026, 11, 11).AddSeconds(1),
                DurationMs = 1000, TextSnapshot = text }
        };
        void Add(int position, string actual) => input.Events.Add(new TypingEvent
        {
            Id = id * 100L + input.Events.Count + 1, TypingSessionContextId = id, SequenceNumber = input.Events.Count,
            Position = position, ExpectedCharacter = text[position].ToString(), ActualCharacter = actual,
            EventType = 0, ElapsedMs = input.Events.Count * 10, KeyCode = null
        });
        for (var i = 0; i < text.Length; i++)
        {
            if (i == 0 && error) Add(i, "x");
            Add(i, text[i].ToString());
        }
        return input;
    }

    private static RegularTypingTelemetryBatch Page(params RegularTypingSessionTelemetry[] inputs)
    {
        var page = new RegularTypingTelemetryBatch { NextAfterSessionId = inputs.LastOrDefault()?.Session.Id ?? 0,
            MayHaveMore = inputs.Length == 100 };
        page.Sessions.AddRange(inputs);
        return page;
    }

    private static AggregatedSkillProfile Profile(params RegularTypingSessionTelemetry[] inputs) =>
        new SkillProfileBuilder().Build(new[] { new ErrorAnalyzer().Analyze(Page(inputs)) });

    private static SkillProfileSnapshot Snapshot(AggregatedSkillProfile profile, int id = 42, string version = "v1") =>
        new() { Id = id, LayoutId = 3, UserId = "user", AlgorithmVersion = version,
            ProfileData = JsonSerializer.Serialize(profile), CreatedAt = new DateTime(2026, 11, 11) };

    private sealed class Fixture
    {
        internal readonly Mock<ITypingTelemetryRepository> Telemetry = new(MockBehavior.Strict);
        internal readonly Mock<ISkillStatisticsRepository> Statistics = new(MockBehavior.Strict);
        internal readonly Mock<IErrorAnalyzer> Analyzer = new(MockBehavior.Strict);
        internal readonly Mock<ISkillProfileBuilder> Builder = new(MockBehavior.Strict);
        internal readonly List<string> Calls = new();
        internal readonly Queue<RegularTypingTelemetryBatch> Pages = new();
        internal readonly List<int> Cursors = new();
        internal readonly List<SkillProfileSnapshot> Snapshots = new();
        internal AggregatedSkillProfile? Persisted;
        internal int ExpectedId;
        internal readonly DateTime Time = new(2026, 11, 11, 12, 34, 56);
        internal CancellationToken Token;

        internal Fixture(params RegularTypingTelemetryBatch[] pages)
        {
            foreach (var page in pages) Pages.Enqueue(page);
            Statistics.Setup(r => r.GetSkillProfileSnapshotsAsync("user", 3)).Returns(() =>
            { Calls.Add("snapshot"); return Task.FromResult(Snapshots); });
            Telemetry.Setup(r => r.GetRegularTypingTelemetryBatchAsync("user", 3, It.IsAny<int>(), 100, It.IsAny<CancellationToken>()))
                .Returns((string _, int _, int cursor, int _, CancellationToken token) =>
                {
                    Calls.Add("page"); Cursors.Add(cursor); Assert.Equal(Token, token);
                    return Task.FromResult(Pages.Dequeue());
                });
            Analyzer.Setup(a => a.Analyze(It.IsAny<RegularTypingTelemetryBatch>())).Returns((RegularTypingTelemetryBatch p) =>
            { Calls.Add("analyze"); return new ErrorAnalyzer().Analyze(p); });
            Builder.Setup(b => b.Build(It.IsAny<IEnumerable<ErrorAnalysisResult>>())).Returns((IEnumerable<ErrorAnalysisResult> a) =>
            { Calls.Add("build"); return new SkillProfileBuilder().Build(a); });
            Statistics.Setup(r => r.ReplaceRegularSkillProfileAsync("user", 3, It.IsAny<AggregatedSkillProfile>(), "v1",
                It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .Returns((string _, int _, AggregatedSkillProfile p, string _, int id, CancellationToken token) =>
                {
                    Calls.Add("persist"); Assert.Equal(Token, token); Persisted = p; ExpectedId = id;
                    return Task.FromResult(new RegularSkillProfilePersistenceResult(43, Time));
                });
        }

        internal RegularSkillProfileRebuilder Service => new(Telemetry.Object, Statistics.Object, Analyzer.Object, Builder.Object);
        internal Task<RegularSkillProfileRebuildResult> Run() => Service.RebuildAsync("user", 3, "v1", Token);
        internal void NoWrite() => Statistics.Verify(r => r.ReplaceRegularSkillProfileAsync(It.IsAny<string>(), It.IsAny<int>(),
            It.IsAny<AggregatedSkillProfile>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EmptyHistory_ReturnsNoTelemetryWithoutClearingBaseline(bool baseline)
    {
        var f = new Fixture(Page(), Page());
        if (baseline) f.Snapshots.Add(Snapshot(Profile(Session())));
        var result = await f.Run();
        Assert.Equal(new RegularSkillProfileRebuildResult(RegularSkillProfileRebuildStatus.NoTelemetry), result);
        Assert.Equal(new[] { "snapshot", "page", "page" }, f.Calls);
        f.NoWrite();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(100)]
    [InlineData(201)]
    public async Task MatchingFullScans_PersistOnceWithAllPagesAndBothSources(int count)
    {
        var inputs = Enumerable.Range(1, count).Select(i => Session(i, (byte)(i % 2))).ToArray();
        var f = new Fixture();
        for (var scan = 0; scan < 2; scan++)
        {
            foreach (var chunk in inputs.Chunk(100)) f.Pages.Enqueue(Page(chunk));
            if (count % 100 == 0) f.Pages.Enqueue(new RegularTypingTelemetryBatch { NextAfterSessionId = count });
        }
        var result = await f.Run();
        Assert.Equal(new RegularSkillProfileRebuildResult(RegularSkillProfileRebuildStatus.Persisted, 43, f.Time), result);
        Assert.Equal(JsonSerializer.Serialize(Profile(inputs)), JsonSerializer.Serialize(f.Persisted));
        Assert.Equal(0, f.ExpectedId);
        Assert.Equal(count, f.Persisted!.ContributingSessionCount);
        var perScan = Enumerable.Range(0, count / 100 + 1).Select(i => i * 100).ToArray();
        Assert.Equal(perScan.Concat(perScan), f.Cursors);
        Assert.Equal("snapshot", f.Calls.First());
        Assert.Equal(new[] { "build", "persist" }, f.Calls.TakeLast(2));
        Assert.Equal(1, f.Calls.Count(c => c == "build"));
        Assert.Equal(1, f.Calls.Count(c => c == "persist"));
        Assert.Equal((count + 99) / 100, f.Calls.Count(c => c == "analyze"));
        Assert.Empty(f.Pages);
    }

    [Fact]
    public async Task Baseline_UsesFirstRepositorySnapshotWithoutFilteringOrRefreshing()
    {
        var f = new Fixture(Page(Session()), Page(Session()));
        f.Snapshots.Add(Snapshot(Profile(Session()), 17));
        f.Snapshots[0].UserResultId = 999;
        f.Snapshots.Add(Snapshot(Profile(Session()), 99, "legacy"));
        await f.Run();
        Assert.Equal(17, f.ExpectedId);
        f.Statistics.Verify(r => r.GetSkillProfileSnapshotsAsync("user", 3), Times.Once);
    }

    [Fact]
    public async Task CompatibleBaseline_AllowsGrowthAndPropertyReordering()
    {
        var f = new Fixture(Page(Session(), Session(2, 1)), Page(Session(), Session(2, 1)));
        var baseline = Snapshot(Profile(Session()));
        baseline.ProfileData = baseline.ProfileData.Replace("\"LayoutId\":3,\"ContributingSessionCount\":1",
            "\"ContributingSessionCount\":1,\"LayoutId\":3");
        f.Snapshots.Add(baseline);
        Assert.Equal(RegularSkillProfileRebuildStatus.Persisted, (await f.Run()).Status);
        Assert.Equal(42, f.ExpectedId);
    }

    [Theory]
    [InlineData("profileSessions")]
    [InlineData("sourceSessions")]
    [InlineData("characterAttempts")]
    [InlineData("characterErrors")]
    [InlineData("characterSessions")]
    [InlineData("bigramOccurrences")]
    [InlineData("bigramErrors")]
    [InlineData("bigramSessions")]
    [InlineData("confusionCount")]
    [InlineData("confusionSessions")]
    [InlineData("missingCharacter")]
    [InlineData("missingBigram")]
    [InlineData("missingConfusion")]
    public async Task BaselineProtection_ChecksEveryHistoricalCounterIndependently(string counter)
    {
        var baseline = Profile(Session(), Session(2));
        var source = baseline.Sources[0];
        var character = source.Characters[0];
        var bigram = source.Combinations[0];
        var confusion = source.Confusions[0];
        var candidate = baseline;
        switch (counter)
        {
            case "profileSessions": candidate = baseline with { ContributingSessionCount = 1 }; break;
            case "sourceSessions": source = source with { ContributingSessionCount = 1 }; break;
            case "characterAttempts": source = source with { Characters = new[] { character with { TotalAttempts = character.TotalAttempts - 1 }, source.Characters[1] } }; break;
            case "characterErrors": source = source with { Characters = new[] { character with { ErrorCount = 1 }, source.Characters[1] } }; break;
            case "characterSessions": source = source with { Characters = new[] { character with { ContributingSessionCount = 1 }, source.Characters[1] } }; break;
            case "bigramOccurrences": source = source with { Combinations = new[] { bigram with { TotalOccurrences = 1 } } }; break;
            case "bigramErrors": source = source with { Combinations = new[] { bigram with { ErrorOccurrences = 1 } } }; break;
            case "bigramSessions": source = source with { Combinations = new[] { bigram with { ContributingSessionCount = 1 } } }; break;
            case "confusionCount": source = source with { Confusions = new[] { confusion with { Count = 1 } } }; break;
            case "confusionSessions": source = source with { Confusions = new[] { confusion with { ContributingSessionCount = 1 } } }; break;
            case "missingCharacter": source = source with { Characters = new[] { source.Characters[1] } }; break;
            case "missingBigram": source = source with { Combinations = Array.Empty<AggregatedCombinationSkill>() }; break;
            case "missingConfusion": source = source with { Confusions = Array.Empty<AggregatedCharacterConfusion>() }; break;
        }
        candidate = candidate with { Sources = new[] { source } };
        var f = new Fixture(Page(Session(), Session(2)), Page(Session(), Session(2)));
        f.Snapshots.Add(Snapshot(baseline));
        // Isolate the guard from builder validation so each individual comparison is exercised.
        f.Builder.Setup(b => b.Build(It.IsAny<IEnumerable<ErrorAnalysisResult>>())).Returns(candidate);
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        f.NoWrite();
    }

    [Theory]
    [InlineData("new")]
    [InlineData("missing")]
    [InlineData("source")]
    [InlineData("text")]
    [InlineData("duration")]
    [InlineData("started")]
    [InlineData("completed")]
    [InlineData("result")]
    [InlineData("actual")]
    [InlineData("expected")]
    [InlineData("position")]
    [InlineData("eventType")]
    [InlineData("sequence")]
    [InlineData("elapsed")]
    [InlineData("key")]
    [InlineData("eventId")]
    [InlineData("eventCount")]
    public async Task ChangedScans_AbortWithoutBuildingOrWriting(string change)
    {
        var second = Session();
        switch (change)
        {
            case "text": second.Session.TextSnapshot = "ac"; break;
            case "duration": second.Session.DurationMs++; break;
            case "started": second.Session.StartedAt = second.Session.StartedAt.AddTicks(1); break;
            case "completed": second.Session.CompletedAt = second.Session.CompletedAt.AddTicks(1); break;
            case "result": second.Session.UserResultId++; break;
            case "actual": second.Events[0].ActualCharacter = "z"; break;
            case "expected": second.Events[0].ExpectedCharacter = "z"; break;
            case "position": second.Events[0].Position++; break;
            case "eventType": second.Events[0].EventType = 1; break;
            case "sequence": second.Events[^1].SequenceNumber++; break;
            case "elapsed": second.Events[0].ElapsedMs++; break;
            case "key": second.Events[0].KeyCode = "KeyX"; break;
            case "eventId": second.Events[0].Id++; break;
            case "eventCount": second.Events.RemoveAt(second.Events.Count - 1); break;
        }
        var page = change switch
        {
            "new" => Page(second, Session(2)), "missing" => Page(), "source" => Page(Session(type: 1)), _ => Page(second)
        };
        var f = new Fixture(Page(Session()), page);
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        Assert.DoesNotContain("build", f.Calls);
        f.NoWrite();
    }

    [Theory]
    [InlineData("duplicate")]
    [InlineData("order")]
    [InlineData("cursor")]
    [InlineData("more")]
    [InlineData("emptyMore")]
    [InlineData("layout")]
    [InlineData("adaptive")]
    [InlineData("source")]
    [InlineData("nullSession")]
    [InlineData("noEvents")]
    [InlineData("nullEvent")]
    [InlineData("eventSession")]
    [InlineData("eventOrder")]
    [InlineData("oversize")]
    public async Task InvalidPages_FailClosed(string problem)
    {
        var input = Session();
        var page = Page(input);
        switch (problem)
        {
            case "duplicate": page = Page(input, input); break;
            case "order": page = Page(Session(2), input); break;
            case "cursor": page = new RegularTypingTelemetryBatch { NextAfterSessionId = 9 }; page.Sessions.Add(input); break;
            case "more": page = new RegularTypingTelemetryBatch { NextAfterSessionId = 1, MayHaveMore = true }; page.Sessions.Add(input); break;
            case "emptyMore": page = new RegularTypingTelemetryBatch { MayHaveMore = true }; break;
            case "layout": input.Session.LayoutId = 4; break;
            case "adaptive": input.Session.AdaptiveExerciseResultId = 1; break;
            case "source": page = Page(Session(type: 2)); break;
            case "nullSession": page.Sessions.Add(null!); break;
            case "noEvents": input.Events.Clear(); break;
            case "nullEvent": input.Events.Add(null!); break;
            case "eventSession": input.Events[0].TypingSessionContextId = 99; break;
            case "eventOrder": input.Events.Reverse(); break;
            case "oversize": page = Page(Enumerable.Range(1, 101).Select(i => Session(i)).ToArray()); break;
        }
        var f = new Fixture(page);
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        f.NoWrite();
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("id")]
    [InlineData("layout")]
    [InlineData("source")]
    public async Task InvalidAnalyzerOutput_Aborts(string problem)
    {
        var f = new Fixture(Page(Session()));
        var valid = new ErrorAnalyzer().Analyze(Page(Session())).Sessions[0];
        var output = problem switch
        {
            "invalid" => new ErrorAnalysisResult(new[] { valid with { Issues = new[] { new TelemetryAnalysisIssue("MissingCompletedPositions") } } }),
            "missing" => new ErrorAnalysisResult(Array.Empty<SessionErrorAnalysis>()),
            "duplicate" => new ErrorAnalysisResult(new[] { valid, valid }),
            "id" => new ErrorAnalysisResult(new[] { valid with { SessionId = 9 } }),
            "layout" => new ErrorAnalysisResult(new[] { valid with { LayoutId = 9 } }),
            _ => new ErrorAnalysisResult(new[] { valid with { ResultType = 1 } })
        };
        f.Analyzer.Setup(a => a.Analyze(It.IsAny<RegularTypingTelemetryBatch>())).Returns(output);
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        f.NoWrite();
    }

    [Theory]
    [InlineData("version")]
    [InlineData("json")]
    [InlineData("missingProperty")]
    [InlineData("duplicateProperty")]
    [InlineData("unknownProperty")]
    [InlineData("casing")]
    [InlineData("rate")]
    [InlineData("counter")]
    [InlineData("nullSources")]
    [InlineData("scope")]
    public async Task IncompatibleBaseline_AbortsBeforeScanning(string problem)
    {
        var snapshot = Snapshot(Profile(Session()));
        switch (problem)
        {
            case "version": snapshot.AlgorithmVersion = "v2"; break;
            case "json": snapshot.ProfileData = "[]"; break;
            case "missingProperty": snapshot.ProfileData = snapshot.ProfileData.Replace("\"ErrorRate\":0.5,", "").Replace(",\"ErrorRate\":0.5", ""); break;
            case "duplicateProperty": snapshot.ProfileData = snapshot.ProfileData.Replace("\"LayoutId\":3", "\"LayoutId\":3,\"LayoutId\":3"); break;
            case "unknownProperty": snapshot.ProfileData = snapshot.ProfileData.Replace("\"LayoutId\":3", "\"LayoutId\":3,\"Extra\":0"); break;
            case "casing": snapshot.ProfileData = snapshot.ProfileData.Replace("LayoutId", "layoutId"); break;
            case "rate": snapshot.ProfileData = snapshot.ProfileData.Replace("\"ErrorRate\":0.5", "\"ErrorRate\":0.2"); break;
            case "counter": snapshot.ProfileData = snapshot.ProfileData.Replace("\"TotalAttempts\":2", "\"TotalAttempts\":0"); break;
            case "nullSources": snapshot.ProfileData = "{\"LayoutId\":3,\"ContributingSessionCount\":1,\"Sources\":null}"; break;
            case "scope": snapshot.LayoutId = 4; break;
        }
        var f = new Fixture(); f.Snapshots.Add(snapshot);
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        Assert.Equal(new[] { "snapshot" }, f.Calls);
        f.NoWrite();
    }

    [Theory]
    [InlineData("attempts")]
    [InlineData("errors")]
    [InlineData("missingCharacter")]
    [InlineData("missingBigram")]
    [InlineData("missingConfusion")]
    [InlineData("source")]
    [InlineData("sessions")]
    public async Task HistoricalRegression_Aborts(string problem)
    {
        var candidate = Session();
        var baselineInput = Session();
        switch (problem)
        {
            case "attempts": baselineInput = Session(text: "abab"); break;
            case "errors": baselineInput.Events.Insert(0, new TypingEvent { Id = 900, TypingSessionContextId = 1,
                Position = 0, ExpectedCharacter = "a", ActualCharacter = "x" });
                for (var i = 0; i < baselineInput.Events.Count; i++) baselineInput.Events[i].SequenceNumber = i;
                break;
            case "missingCharacter": baselineInput = Session(text: "ac"); break;
            case "missingBigram": baselineInput = Session(text: "ba"); break;
            case "missingConfusion": baselineInput.Events[0].ActualCharacter = "z"; break;
            case "source": baselineInput = Session(type: 1); break;
        }
        var baseline = problem == "sessions" ? Profile(Session(), Session(2)) : Profile(baselineInput);
        var f = new Fixture(Page(candidate), Page(Session())); f.Snapshots.Add(Snapshot(baseline));
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        Assert.Contains("build", f.Calls);
        f.NoWrite();
    }

    [Theory]
    [InlineData("retrieval")]
    [InlineData("builder")]
    [InlineData("persistence")]
    [InlineData("conflict")]
    public async Task DependencyFailures_PropagateWithoutRetry(string stage)
    {
        var f = new Fixture(Page(Session()), Page(Session()));
        var error = new InvalidOperationException(stage);
        if (stage == "retrieval") f.Telemetry.Setup(r => r.GetRegularTypingTelemetryBatchAsync("user", 3, 0, 100,
            It.IsAny<CancellationToken>())).ThrowsAsync(error);
        else if (stage == "builder") f.Builder.Setup(b => b.Build(It.IsAny<IEnumerable<ErrorAnalysisResult>>())).Throws(error);
        else f.Statistics.Setup(r => r.ReplaceRegularSkillProfileAsync("user", 3, It.IsAny<AggregatedSkillProfile>(), "v1", 0,
            It.IsAny<CancellationToken>())).ThrowsAsync(error);
        Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(f.Run));
        if (stage is "retrieval" or "builder") f.NoWrite();
        else f.Statistics.Verify(r => r.ReplaceRegularSkillProfileAsync("user", 3, It.IsAny<AggregatedSkillProfile>(), "v1", 0,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("snapshot")]
    [InlineData("scan")]
    [InlineData("build")]
    [InlineData("persist")]
    public async Task Cancellation_PropagatesWithoutRetryOrFalseSuccess(string stage)
    {
        using var cts = new CancellationTokenSource();
        var f = new Fixture(Page(Session()), Page(Session())) { Token = cts.Token };
        if (stage == "start") cts.Cancel();
        if (stage == "snapshot") f.Statistics.Setup(r => r.GetSkillProfileSnapshotsAsync("user", 3))
            .Callback(cts.Cancel).ReturnsAsync(new List<SkillProfileSnapshot>());
        if (stage == "scan") f.Analyzer.Setup(a => a.Analyze(It.IsAny<RegularTypingTelemetryBatch>()))
            .Callback(cts.Cancel).Returns((RegularTypingTelemetryBatch p) => new ErrorAnalyzer().Analyze(p));
        if (stage == "build") f.Builder.Setup(b => b.Build(It.IsAny<IEnumerable<ErrorAnalysisResult>>()))
            .Callback(cts.Cancel).Returns((IEnumerable<ErrorAnalysisResult> a) => new SkillProfileBuilder().Build(a));
        if (stage == "persist") f.Statistics.Setup(r => r.ReplaceRegularSkillProfileAsync("user", 3, It.IsAny<AggregatedSkillProfile>(),
            "v1", 0, cts.Token)).ThrowsAsync(new OperationCanceledException(cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(f.Run);
        if (stage != "persist") f.NoWrite();
        if (stage == "start") Assert.Empty(f.Calls);
    }

    [Theory]
    [InlineData(null, 3, "v1")]
    [InlineData(" ", 3, "v1")]
    [InlineData("user", 0, "v1")]
    [InlineData("user", 3, null)]
    [InlineData("user", 3, "\t")]
    [InlineData("user", 3, "1234567890123456789012345678901")]
    public async Task InvalidInputs_DoNotAccessRepositories(string? user, int layout, string? version)
    {
        var f = new Fixture();
        await Assert.ThrowsAnyAsync<ArgumentException>(() => f.Service.RebuildAsync(user!, layout, version!));
        Assert.Empty(f.Calls);
    }

    [Fact]
    public async Task RepositoryCalls_AreAwaitedSequentially()
    {
        var f = new Fixture(Page(Session()), Page(Session()));
        var gate = new TaskCompletionSource<List<SkillProfileSnapshot>>(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Statistics.Setup(r => r.GetSkillProfileSnapshotsAsync("user", 3)).Returns(gate.Task);
        var rebuild = f.Run();
        f.Telemetry.VerifyNoOtherCalls();
        gate.SetResult(new List<SkillProfileSnapshot>());
        await rebuild;
        Assert.Equal(1, f.Calls.Count(c => c == "persist"));
    }

    [Fact]
    public async Task FirstScanIsAwaitedBeforeSecondScanAndPersistence()
    {
        var f = new Fixture();
        var first = new TaskCompletionSource<RegularTypingTelemetryBatch>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<RegularTypingTelemetryBatch>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        f.Telemetry.Setup(r => r.GetRegularTypingTelemetryBatchAsync("user", 3, 0, 100, default)).Returns(() =>
        {
            if (++calls == 1) return first.Task;
            secondStarted.TrySetResult();
            return second.Task;
        });
        var rebuild = f.Run();
        f.Telemetry.Verify(r => r.GetRegularTypingTelemetryBatchAsync("user", 3, 0, 100, default), Times.Once);
        f.NoWrite();
        first.SetResult(Page(Session()));
        await secondStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        f.NoWrite();
        second.SetResult(Page(Session()));
        await rebuild;
        Assert.Equal(1, f.Calls.Count(c => c == "persist"));
    }

    [Fact]
    public async Task OverlongUserId_IsRejectedWithoutTruncation()
    {
        var f = new Fixture();
        await Assert.ThrowsAsync<ArgumentException>(() => f.Service.RebuildAsync(new string('u', 451), 3, "v1"));
        Assert.Empty(f.Calls);
    }

    [Fact]
    public async Task ScanComparison_PreservesExactUtf16AndFreezesMutableObjects()
    {
        var input = Session();
        input.Events[0].KeyCode = "\uD800";
        var f = new Fixture();
        var call = 0;
        f.Telemetry.Setup(r => r.GetRegularTypingTelemetryBatchAsync("user", 3, 0, 100, default)).Returns(() =>
        {
            if (++call == 2) input.Events[0].KeyCode = "\uD801";
            return Task.FromResult(Page(input));
        });
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        f.NoWrite();
    }

    [Fact]
    public async Task DuplicateSessionAcrossPages_IsRejected()
    {
        var f = new Fixture(Page(Enumerable.Range(1, 100).Select(i => Session(i)).ToArray()), Page(Session(100)));
        await Assert.ThrowsAsync<InvalidOperationException>(f.Run);
        Assert.Equal(new[] { 0, 100 }, f.Cursors);
        f.NoWrite();
    }
}
