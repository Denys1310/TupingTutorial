namespace TouchTupingTrainerBackend.Tests.Services;

public class SkillProfileBuilderTest
{
    private static ErrorAnalysisResult Analyze(int id, string text, string attempts, byte source = 0, int layout = 2)
    {
        var input = new RegularTypingSessionTelemetry
        {
            ResultType = source,
            Session = new TypingSessionContext { Id = id, UserResultId = id, LayoutId = layout, TextSnapshot = text }
        };
        var position = 0;
        foreach (var actual in attempts)
        {
            var expected = text[position].ToString();
            input.Events.Add(new TypingEvent { TypingSessionContextId = id, SequenceNumber = input.Events.Count,
                Position = position, ExpectedCharacter = expected, ActualCharacter = actual.ToString() });
            if (actual.ToString() == expected) position++;
        }
        var batch = new RegularTypingTelemetryBatch();
        batch.Sessions.Add(input);
        return new ErrorAnalyzer().Analyze(batch);
    }

    private static AggregatedSkillProfile Build(params ErrorAnalysisResult[] input) => new SkillProfileBuilder().Build(input);

    [Fact]
    public void SingleSessionPreservesCountersAndMetadata()
    {
        var profile = Build(Analyze(1, "при", "питри"));
        Assert.Equal(2, profile.LayoutId);
        Assert.Equal(1, profile.ContributingSessionCount);
        var source = Assert.Single(profile.Sources);
        Assert.Equal((byte)0, source.ResultType);
        Assert.Equal(1, source.ContributingSessionCount);
        Assert.Equal(new AggregatedCharacterSkill("р", 3, 2, 1), Assert.Single(source.Characters, c => c.Character == "р"));
        Assert.Equal(2d / 3, Assert.Single(source.Characters, c => c.Character == "р").ErrorRate);
        Assert.All(source.Combinations, c => Assert.Equal(new BigramErrorStatistics(c.Bigram, 1, 1).ErrorRate, c.ErrorRate));
        Assert.All(source.Confusions, c => Assert.Equal(1, c.Count));
    }

    [Fact]
    public void SumsAttemptsRatherThanAveragingSessionRates()
    {
        var profile = Build(Analyze(1, "a", "xa"), Analyze(2, "aaaaaaaaa", "aaaaaaaaa"));
        var character = Assert.Single(Assert.Single(profile.Sources).Characters);
        Assert.Equal(new AggregatedCharacterSkill("a", 11, 1, 2), character);
        Assert.Equal(1d / 11, character.ErrorRate);
        Assert.Equal(2, profile.ContributingSessionCount);
    }

    [Fact]
    public void SumsBigramOccurrencesRatherThanAveragingRates()
    {
        var source = Assert.Single(Build(Analyze(1, "ab", "xab"), Analyze(2, "abababab", "abababab")).Sources);
        var ab = Assert.Single(source.Combinations, c => c.Bigram == "ab");
        Assert.Equal(new AggregatedCombinationSkill("ab", 5, 1, 2), ab);
        Assert.Equal(0.2, ab.ErrorRate);
        Assert.Equal(1, Assert.Single(source.Combinations, c => c.Bigram == "ba").ContributingSessionCount);
    }

    [Fact]
    public void SumsDirectedConfusionsAndCountsOnlySessionsContainingEachKey()
    {
        var source = Assert.Single(Build(Analyze(1, "ab", "bbaab"), Analyze(2, "a", "ba"), Analyze(3, "c", "c")).Sources);
        Assert.Equal(new[] { new AggregatedCharacterConfusion("a", "b", 3, 2), new("b", "a", 1, 1) }, source.Confusions);
        Assert.Equal(3, source.ContributingSessionCount);
        Assert.Equal(2, Assert.Single(source.Characters, c => c.Character == "a").ContributingSessionCount);
        Assert.Equal(1, Assert.Single(source.Characters, c => c.Character == "c").ContributingSessionCount);
    }

    [Fact]
    public void ExerciseAndTestingRemainSeparate()
    {
        var profile = Build(Analyze(1, "ab", "xab", 1), Analyze(2, "ab", "ab", 0));
        Assert.Equal(new byte[] { 0, 1 }, profile.Sources.Select(s => s.ResultType));
        Assert.All(profile.Sources, s => Assert.Equal(1, s.ContributingSessionCount));
        Assert.Equal(0, profile.Sources[0].Characters.Sum(c => c.ErrorCount));
        Assert.Equal(1, profile.Sources[1].Characters.Sum(c => c.ErrorCount));
        Assert.Empty(profile.Sources[0].Confusions);
        Assert.Single(profile.Sources[1].Confusions);
    }

    [Fact]
    public void DuplicateSessionIdsRejectEvenAcrossSourcesAndBatches()
    {
        Assert.Throws<ArgumentException>(() => Build(Analyze(1, "a", "a"), Analyze(1, "a", "a")));
        Assert.Throws<ArgumentException>(() => Build(Analyze(1, "a", "a", 0), Analyze(1, "a", "a", 1)));
        var analysis = Analyze(1, "a", "a");
        Assert.Throws<ArgumentException>(() => Build(new ErrorAnalysisResult(new[] { analysis.Sessions[0], analysis.Sessions[0] })));
    }

    [Fact]
    public void InvalidSessionIsRejectedRatherThanCountedAsPerfect()
    {
        var invalid = Analyze(2, "ab", "a");
        Assert.False(invalid.Sessions[0].IsValid);
        Assert.Throws<ArgumentException>(() => Build(Analyze(1, "a", "a"), invalid));
    }

    [Fact]
    public void MixedLayoutsAreRejectedAcrossSources()
    {
        Assert.Throws<ArgumentException>(() => Build(Analyze(1, "a", "a", 0, 2), Analyze(2, "a", "a", 1, 3)));
    }

    [Fact]
    public void EmptyInputHasNoLayoutOrSourcesButEmptyTextSessionsStillContribute()
    {
        var empty = Build(new ErrorAnalysisResult(Array.Empty<SessionErrorAnalysis>()));
        Assert.Null(empty.LayoutId);
        Assert.Equal(0, empty.ContributingSessionCount);
        Assert.Empty(empty.Sources);
        Assert.Empty(Build().Sources);
        var text = Build(Analyze(1, "", ""));
        Assert.Equal(2, text.LayoutId);
        Assert.Equal(1, text.ContributingSessionCount);
        Assert.Empty(Assert.Single(text.Sources).Characters);
    }

    [Fact]
    public void OrderingIsOrdinalAndIndependentOfInputOrder()
    {
        var one = Analyze(1, "zAb", "xzAab");
        var two = Analyze(2, "ba", "yba", 1);
        var forward = Build(one, two);
        var reverse = Build(two, one);
        forward.Should().BeEquivalentTo(reverse, options => options.WithStrictOrdering());
        Assert.Equal(new[] { "A", "b", "z" }, forward.Sources[0].Characters.Select(c => c.Character));
        Assert.Equal(new[] { "Ab", "zA" }, forward.Sources[0].Combinations.Select(c => c.Bigram));
    }

    [Fact]
    public void CheckedCounterOverflowThrowsWithoutMutatingInput()
    {
        var session = new SessionErrorAnalysis(1, 2, 0, Array.Empty<TelemetryAnalysisIssue>(),
            new[] { new CharacterErrorStatistics("a", int.MaxValue, 0) },
            Array.Empty<CharacterConfusionStatistics>(), new[] { new BigramErrorStatistics("aa", int.MaxValue - 1, 0) });
        var input = new ErrorAnalysisResult(new[] { session });
        Assert.Throws<OverflowException>(() => Build(input, Analyze(2, "a", "a")));
        Assert.Equal(int.MaxValue, session.Characters[0].TotalAttempts);
    }

    [Theory]
    [InlineData("negative")]
    [InlineData("zero")]
    [InlineData("allErrors")]
    [InlineData("missingConfusions")]
    [InlineData("duplicateCharacter")]
    [InlineData("duplicateBigram")]
    [InlineData("duplicateConfusion")]
    [InlineData("invalidBigram")]
    [InlineData("invalidBigramCount")]
    [InlineData("invalidCharacter")]
    [InlineData("sameConfusion")]
    [InlineData("unknownConfusionCharacter")]
    [InlineData("zeroConfusion")]
    [InlineData("adaptiveSource")]
    [InlineData("missingId")]
    [InlineData("missingLayout")]
    [InlineData("nullIssues")]
    [InlineData("nullCharacters")]
    [InlineData("nullBigrams")]
    [InlineData("nullConfusions")]
    [InlineData("missingBigrams")]
    [InlineData("nullCharacter")]
    [InlineData("nullBigram")]
    [InlineData("nullConfusion")]
    public void RejectsMalformedPublicModels(string change)
    {
        var session = Analyze(1, "ab", "xab").Sessions[0];
        session = change switch
        {
            "negative" => session with { Characters = new[] { new CharacterErrorStatistics("a", 2, -1) } },
            "zero" => session with { Characters = new[] { new CharacterErrorStatistics("a", 0, 0) } },
            "allErrors" => session with { Characters = new[] { new CharacterErrorStatistics("a", 2, 2) } },
            "missingConfusions" => session with { Confusions = Array.Empty<CharacterConfusionStatistics>() },
            "duplicateCharacter" => session with { Characters = session.Characters.Concat(session.Characters).ToArray() },
            "duplicateBigram" => session with { Bigrams = session.Bigrams.Concat(session.Bigrams).ToArray() },
            "duplicateConfusion" => session with { Confusions = session.Confusions.Concat(session.Confusions).ToArray() },
            "invalidBigram" => session with { Bigrams = new[] { new BigramErrorStatistics("z", 1, 0) } },
            "invalidBigramCount" => session with { Bigrams = new[] { new BigramErrorStatistics("ab", 1, 2) } },
            "invalidCharacter" => session with { Characters = new[] { new CharacterErrorStatistics("😀", 2, 1) } },
            "sameConfusion" => session with { Confusions = new[] { new CharacterConfusionStatistics("a", "a", 1) } },
            "unknownConfusionCharacter" => session with { Confusions = new[] { new CharacterConfusionStatistics("z", "a", 1) } },
            "zeroConfusion" => session with { Confusions = new[] { new CharacterConfusionStatistics("a", "x", 0) } },
            "adaptiveSource" => session with { ResultType = 3 },
            "missingId" => session with { SessionId = null },
            "missingLayout" => session with { LayoutId = null },
            "nullIssues" => session with { Issues = null! },
            "nullCharacters" => session with { Characters = null! },
            "nullBigrams" => session with { Bigrams = null! },
            "nullConfusions" => session with { Confusions = null! },
            "missingBigrams" => session with { Bigrams = Array.Empty<BigramErrorStatistics>() },
            "nullCharacter" => session with { Characters = new CharacterErrorStatistics[] { null! } },
            "nullBigram" => session with { Bigrams = new BigramErrorStatistics[] { null! } },
            "nullConfusion" => session with { Confusions = new CharacterConfusionStatistics[] { null! } },
            _ => throw new InvalidOperationException()
        };
        Assert.Throws<ArgumentException>(() => Build(new ErrorAnalysisResult(new[] { session })));
    }

    [Fact]
    public void NullCollectionsAndRecordsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new SkillProfileBuilder().Build(null!));
        Assert.Throws<ArgumentException>(() => Build(new ErrorAnalysisResult[] { null! }));
        Assert.Throws<ArgumentException>(() => Build(new ErrorAnalysisResult(null!)));
        Assert.Throws<ArgumentException>(() => Build(new ErrorAnalysisResult(new SessionErrorAnalysis[] { null! })));
    }
}
