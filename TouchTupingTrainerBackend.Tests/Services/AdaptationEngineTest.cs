using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Services;

public class AdaptationEngineTest
{
    private readonly AdaptationEngine engine = new();

    // Real analyzer/builder output keeps fixtures consistent with completed telemetry semantics.
    private static AggregatedSkillProfile Profile(params (byte Source, string Text, int Errors)[] sessions)
    {
        var batch = new RegularTypingTelemetryBatch();
        foreach (var item in sessions)
        {
            var id = batch.Sessions.Count + 1;
            var session = new RegularTypingSessionTelemetry
            {
                ResultType = item.Source,
                Session = new TypingSessionContext { Id = id, UserResultId = id, LayoutId = 2, TextSnapshot = item.Text }
            };
            for (var position = 0; position < item.Text.Length; position++)
            {
                var expected = item.Text[position].ToString();
                for (var error = 0; error < (position == 0 ? item.Errors : 0); error++) Add("!");
                Add(expected);
                void Add(string actual) => session.Events.Add(new TypingEvent { TypingSessionContextId = id,
                    SequenceNumber = session.Events.Count, Position = position, ExpectedCharacter = expected,
                    ActualCharacter = actual });
            }
            batch.Sessions.Add(session);
        }
        return new SkillProfileBuilder().Build([new ErrorAnalyzer().Analyze(batch)]);
    }

    private AdaptationDecision Decide(AggregatedSkillProfile profile, AdaptationOptions? options = null,
        string policy = "abcdAB") => engine.CreatePlan(new(profile, 2, "en", policy.Select(c => c.ToString()).ToArray()), options ?? new());

    [Theory]
    [InlineData(1.0, 1.5)]
    [InlineData(2.0, 1.0)]
    [InlineData(double.MaxValue, double.MaxValue)]
    public void WeightedMeanUsesSourceRates(double regular, double testing)
    {
        var plan = Decide(Profile((0, "aaaaaaaaa", 1), (1, "aaaaa", 5)),
            new() { RegularWeight = regular, TestingWeight = testing }).Plan!;
        var target = Assert.Single(plan.Characters);
        var scale = Math.Max(regular, testing);
        Assert.Equal(((regular / scale) * .1 + (testing / scale) * .5) / (regular / scale + testing / scale), target.Score, 12);
        Assert.Equal(20, target.Observations);
        Assert.Equal(6, target.Errors);
        Assert.Equal(new byte[] { 0, 1 }, target.Sources.Select(s => s.ResultType));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void SingleSourceDoesNotInventMissingEvidence(byte source)
    {
        var target = Assert.Single(Decide(Profile((source, "aaaaaaaaa", 1))).Plan!.Characters);
        Assert.Equal(.1, target.Score, 12);
        Assert.Equal(source, Assert.Single(target.Sources).ResultType);
    }

    [Fact]
    public void MissingTargetInOtherSourceDoesNotDiluteRate()
    {
        var targets = Decide(Profile((0, "aaaaaaaaa", 1), (1, "bbbbbbbbb", 1))).Plan!.Characters;
        Assert.All(targets, t => Assert.Equal(.1, t.Score, 12));
        Assert.All(targets, t => Assert.Single(t.Sources));
    }

    [Theory]
    [InlineData(8, AdaptationStatus.InsufficientObservations)]
    [InlineData(9, AdaptationStatus.PlanCreated)]
    public void ObservationBoundary(int positions, AdaptationStatus status) =>
        Assert.Equal(status, Decide(Profile((0, new string('a', positions), 1))).Status);

    [Fact]
    public void ObservationsCombineWithoutWeights()
    {
        Assert.Equal(AdaptationStatus.PlanCreated, Decide(Profile((0, "aaaa", 1), (1, "aaaa", 1))).Status);
        Assert.Equal(AdaptationStatus.InsufficientObservations, Decide(Profile((1, "aaaa", 1))).Status);
    }

    [Fact]
    public void SufficientPerfectDataHasDistinctStatus()
    {
        var decision = Decide(Profile((0, "aaaaaaaaaaa", 0)));
        Assert.Equal(AdaptationStatus.NoProblematicTargets, decision.Status);
        Assert.Null(decision.Plan);
        Assert.Equal(AdaptationStatus.InsufficientObservations, Decide(new(null, 0, [])).Status);
    }

    [Fact]
    public void RanksIndependentlyWithLimitsAndAllowsOverlap()
    {
        var plan = Decide(Profile((0, "aaaaaaaaaaa", 1), (0, "bbbbbbbbbbb", 4),
            (0, "ccccccccccc", 3), (1, "ddddddddddd", 2))).Plan!;
        Assert.Equal(new[] { "b", "c", "d" }, plan.Characters.Select(t => t.Key));
        Assert.Equal(new[] { "aa", "bb" }, plan.Bigrams.Select(t => t.Key));
        Assert.Contains(plan.Characters, t => t.Key == "b");
        Assert.Equal(2, plan.LayoutId);
        Assert.Equal("en", plan.Language);
        Assert.Equal("1", plan.StrategyVersion);
        Assert.Equal(new[] { 1, 2, 3, 4 }, plan.Exercises.Select(e => e.Order));
        Assert.Equal(new[] { AdaptationExerciseType.IsolatedCharacters, AdaptationExerciseType.Combinations,
            AdaptationExerciseType.Words, AdaptationExerciseType.PracticalText }, plan.Exercises.Select(e => e.Type));
    }

    [Fact]
    public void OrdinalTiesCasePolicyAndFewerTargets()
    {
        var profile = Profile((0, "aaaaaaaaaaa", 1), (1, "AAAAAAAAAAA", 1));
        Assert.Equal(new[] { "A", "a" }, Decide(profile).Plan!.Characters.Select(t => t.Key));
        var plan = Decide(profile, policy: "a").Plan!;
        Assert.Equal("a", Assert.Single(plan.Characters).Key);
        Assert.Equal("aa", Assert.Single(plan.Bigrams).Key);
        Assert.Equal(AdaptationStatus.InsufficientObservations, Decide(profile, policy: "b").Status);
    }

    [Fact]
    public void MissingCategoriesStayEmptyWithoutExpansion()
    {
        var characterOnly = Decide(Profile((0, "aaaaaaaaa", 1))).Plan!;
        Assert.Single(characterOnly.Characters);
        Assert.Empty(characterOnly.Bigrams);
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(11, 1)]
    public void BigramObservationBoundary(int positions, int expectedTargets)
    {
        var plan = Decide(Profile((0, new string('a', positions), 1))).Plan!;
        Assert.Equal(expectedTargets, plan.Bigrams.Count);
    }

    [Fact]
    public void BigramObservationsCombineAcrossSources()
    {
        var plan = Decide(Profile((0, "aaaaaa", 1), (1, "aaaaaa", 1))).Plan!;
        Assert.Equal(10, Assert.Single(plan.Bigrams).Observations);
    }

    [Fact]
    public void UnsupportedBigramIsFilteredEvenWhenOneConstituentIsSupported()
    {
        var plan = Decide(Profile((0, "ababababababababababab", 1)), policy: "a").Plan!;
        Assert.Single(plan.Characters);
        Assert.Empty(plan.Bigrams);
    }

    [Fact]
    public void MissingCharacterStatisticsCannotSupportValidBigramStatistics()
    {
        var profile = Profile((0, "aaaaaaaaaaa", 1));
        var source = profile.Sources[0] with { Characters = [], Confusions = [] };
        Assert.Throws<ArgumentException>(() => Decide(profile with { Sources = [source] }));
    }

    [Fact]
    public void ReorderedCollectionsProduceIdenticalDecision()
    {
        var profile = Profile((0, "ababababababababababab", 2), (1, "bababababababababababa", 3));
        var reordered = profile with { Sources = profile.Sources.Reverse().Select(s => s with
        { Characters = s.Characters.Reverse().ToArray(), Combinations = s.Combinations.Reverse().ToArray(),
            Confusions = s.Confusions.Reverse().ToArray() }).ToArray() };
        Assert.Equal(JsonSerializer.Serialize(Decide(profile)), JsonSerializer.Serialize(Decide(reordered)));
    }

    [Fact]
    public void MalformedProfilesAreRejectedBeforeFiltering()
    {
        var profile = Profile((0, "aaaaaaaaaaa", 1));
        var source = profile.Sources[0];
        var character = source.Characters[0];
        var badSources = new[]
        {
            source with { ResultType = 2 },
            source with { Characters = [character, character] },
            source with { Characters = [character with { TotalAttempts = 0 }] },
            source with { Characters = [character with { ErrorCount = -1 }] },
            source with { Characters = [character with { ErrorCount = character.TotalAttempts }] },
            source with { Characters = [character with { Character = "ab" }] },
            source with { Characters = [character with { Character = "\ud800" }] },
            source with { Combinations = [source.Combinations[0], source.Combinations[0]] },
            source with { Combinations = [source.Combinations[0] with { ErrorOccurrences = 99 }] },
            source with { Combinations = [source.Combinations[0] with { TotalOccurrences = 0 }] },
            source with { Combinations = [source.Combinations[0] with { Bigram = "a" }] },
            source with { Confusions = [] },
            source with { ContributingSessionCount = 0 }
        };
        foreach (var bad in badSources)
            Assert.Throws<ArgumentException>(() => Decide(profile with { Sources = [bad] }, policy: "b"));
        Assert.Throws<ArgumentException>(() => Decide(profile with { Sources = [source, source] }));
        Assert.Throws<ArgumentException>(() => Decide(profile with { LayoutId = 3 }));
        Assert.Throws<ArgumentNullException>(() => Decide(null!));
    }

    [Fact]
    public void InvalidOptionsAndPoliciesAreRejected()
    {
        var profile = Profile((0, "aaaaaaaaaaa", 1));
        foreach (var options in new AdaptationOptions[]
        {
            new() { RegularWeight = double.NaN }, new() { TestingWeight = double.PositiveInfinity },
            new() { RegularWeight = 0 }, new() { TestingWeight = -1 }, new() { MinimumObservations = 0 },
            new() { MaximumCharacters = 0 }, new() { MaximumBigrams = 0 },
            new() { MaximumCharacters = 4 }, new() { MaximumBigrams = 3 }
        }) Assert.Throws<ArgumentException>(() => Decide(profile, options));
        foreach (var policy in new IReadOnlyCollection<string>[] { [], ["a", "a"], ["ab"], ["\ud800"] })
            Assert.Throws<ArgumentException>(() => engine.CreatePlan(new(profile, 2, "en", policy), new()));
        Assert.Throws<ArgumentException>(() => engine.CreatePlan(new(profile, 2, "", ["a"]), new()));
    }

    [Fact]
    public void ServiceHasNoExternalDependencies() => Assert.Empty(Assert.Single(typeof(AdaptationEngine).GetConstructors()).GetParameters());
}

