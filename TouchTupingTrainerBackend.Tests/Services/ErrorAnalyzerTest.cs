namespace TouchTupingTrainerBackend.Tests.Services;

public class ErrorAnalyzerTest
{
    private static RegularTypingSessionTelemetry Session(string text, string attempts, byte resultType = 0, int id = 1)
    {
        var input = new RegularTypingSessionTelemetry
        {
            ResultType = resultType,
            Session = new TypingSessionContext { Id = id, UserResultId = id, LayoutId = 2, TextSnapshot = text }
        };
        var position = 0;
        foreach (var actual in attempts)
        {
            var expected = text[position];
            input.Events.Add(new TypingEvent
            {
                TypingSessionContextId = id, SequenceNumber = input.Events.Count,
                Position = position, ExpectedCharacter = expected.ToString(), ActualCharacter = actual.ToString()
            });
            if (actual == expected) position++;
        }
        return input;
    }

    private static SessionErrorAnalysis Analyze(RegularTypingSessionTelemetry input)
    {
        var batch = new RegularTypingTelemetryBatch();
        batch.Sessions.Add(input);
        return Assert.Single(new ErrorAnalyzer().Analyze(batch).Sessions);
    }

    private static void Rejected(RegularTypingSessionTelemetry input, string code)
    {
        var result = Analyze(input);
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Code == code);
        Assert.Empty(result.Characters);
        Assert.Empty(result.Confusions);
        Assert.Empty(result.Bigrams);
    }

    [Fact]
    public void FullyCorrectTyping()
    {
        var result = Analyze(Session("aba", "aba"));
        Assert.True(result.IsValid);
        Assert.Equal(new[] { new CharacterErrorStatistics("a", 2, 0), new("b", 1, 0) }, result.Characters);
        Assert.All(result.Characters, c => Assert.Equal(0d, c.ErrorRate));
        Assert.Empty(result.Confusions);
        Assert.Equal(new[] { new BigramErrorStatistics("ab", 1, 0), new("ba", 1, 0) }, result.Bigrams);
    }

    [Fact]
    public void SingleMistakeRetainsErrorAfterSuccess()
    {
        var result = Analyze(Session("ab", "xab"));
        Assert.True(result.IsValid);
        var character = Assert.Single(result.Characters, c => c.Character == "a");
        Assert.Equal(2, character.TotalAttempts);
        Assert.Equal(1, character.ErrorCount);
        Assert.Equal(0.5, character.ErrorRate);
        Assert.Equal(new CharacterConfusionStatistics("a", "x", 1), Assert.Single(result.Confusions));
        Assert.Equal(new BigramErrorStatistics("ab", 1, 1), Assert.Single(result.Bigrams));
    }

    [Fact]
    public void MultipleErrorsAtSamePositionAreAttemptsButNotExtraBigramOccurrences()
    {
        var result = Analyze(Session("при", "питри"));
        Assert.True(result.IsValid);
        var character = Assert.Single(result.Characters, c => c.Character == "р");
        Assert.Equal(new CharacterErrorStatistics("р", 3, 2), character);
        Assert.Equal(2d / 3, character.ErrorRate);
        Assert.Equal(new[] { new BigramErrorStatistics("пр", 1, 1), new("ри", 1, 1) }, result.Bigrams);
        Assert.Equal(new[] { new CharacterConfusionStatistics("р", "и", 1), new("р", "т", 1) }, result.Confusions);
    }

    [Fact]
    public void ConfusionsRetainDirectionAndFrequency()
    {
        var result = Analyze(Session("ab", "bbaab"));
        Assert.True(result.IsValid);
        Assert.Equal(new[] { new CharacterConfusionStatistics("a", "b", 2), new("b", "a", 1) }, result.Confusions);
    }

    [Fact]
    public void RepeatedOverlappingBigramsUseTargetPositions()
    {
        var result = Analyze(Session("aaaa", "aaxaa"));
        Assert.True(result.IsValid);
        var bigram = Assert.Single(result.Bigrams);
        Assert.Equal(new BigramErrorStatistics("aa", 3, 2), bigram);
        Assert.Equal(2d / 3, bigram.ErrorRate);
    }

    [Fact]
    public void ErrorsAtBothPositionsCountAsOneErroneousBigram()
    {
        var result = Analyze(Session("ab", "xxayyb"));
        Assert.True(result.IsValid);
        Assert.Equal(new BigramErrorStatistics("ab", 1, 1), Assert.Single(result.Bigrams));
        Assert.Equal(4, result.Characters.Sum(c => c.ErrorCount));
    }

    [Fact]
    public void EmptyTextWithoutEventsIsValidAndHasNoStatistics()
    {
        var result = Analyze(Session("", ""));
        Assert.True(result.IsValid);
        Assert.Empty(result.Characters);
        Assert.Empty(result.Bigrams);
        Assert.Empty(result.Confusions);
    }

    [Fact]
    public void MissingPositionsRejectEntireSession()
    {
        Rejected(Session("ab", "a"), "MissingCompletedPositions");
        Rejected(Session("a", "x"), "MissingCompletedPositions");
        Rejected(Session("a", ""), "MissingCompletedPositions");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void RejectsInvalidPositions(int position)
    {
        var input = Session("a", "a");
        input.Events[0].Position = position;
        Rejected(input, "PositionOutOfBounds");
    }

    [Theory]
    [InlineData("duplicate", "DuplicateSequence")]
    [InlineData("order", "SequenceOutOfOrder")]
    [InlineData("negative", "InvalidSequence")]
    public void RejectsInvalidSequence(string change, string code)
    {
        var input = Session("ab", "ab");
        if (change == "duplicate") input.Events[1].SequenceNumber = 0;
        if (change == "order") input.Events.Reverse();
        if (change == "negative") input.Events[0].SequenceNumber = -1;
        Rejected(input, code);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RejectsUnsupportedEventTypes(byte type)
    {
        var input = Session("a", "a");
        input.Events[0].EventType = type;
        Rejected(input, "UnsupportedEventType");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("😀")]
    [InlineData("\uD800")]
    [InlineData("e\u0301")]
    public void RejectsInvalidExpectedOrActualValues(string? value)
    {
        var expected = Session("a", "a");
        expected.Events[0].ExpectedCharacter = value;
        Rejected(expected, "InvalidCharacter");
        var actual = Session("a", "a");
        actual.Events[0].ActualCharacter = value;
        Rejected(actual, "InvalidCharacter");
    }

    [Fact]
    public void RejectsSnapshotMismatchAndNullText()
    {
        var mismatch = Session("a", "a");
        mismatch.Events[0].ExpectedCharacter = "A";
        Rejected(mismatch, "ExpectedCharacterMismatch");
        var missing = Session("a", "a");
        missing.Session.TextSnapshot = null!;
        Rejected(missing, "MissingText");
    }

    [Fact]
    public void RejectsSupplementaryTextRatherThanSplittingSurrogatePairs()
    {
        Rejected(Session("😀", ""), "UnsupportedUnicode");
    }

    [Fact]
    public void UsesOrdinalUtf16UnitsWithoutNormalization()
    {
        var result = Analyze(Session("e\u0301A ", "e\u0301aA "));
        Assert.True(result.IsValid);
        Assert.Contains(result.Characters, c => c.Character == "\u0301");
        Assert.Contains(result.Confusions, c => c.ExpectedCharacter == "A" && c.ActualCharacter == "a");
        Assert.Contains(result.Characters, c => c.Character == " ");
    }

    [Fact]
    public void KeepsExerciseAndTestSessionsSeparate()
    {
        var batch = new RegularTypingTelemetryBatch();
        batch.Sessions.Add(Session("a", "xa", 0, 1));
        batch.Sessions.Add(Session("a", "a", 1, 2));
        var result = new ErrorAnalyzer().Analyze(batch);
        Assert.All(result.Sessions, s => Assert.True(s.IsValid));
        Assert.Equal(new byte[] { 0, 1 }, result.Sessions.Select(s => s.ResultType));
        Assert.Equal(new[] { 1, 0 }, result.Sessions.Select(s => Assert.Single(s.Characters).ErrorCount));
        Assert.All(result.Sessions, s => Assert.Equal(2, s.LayoutId));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(255)]
    public void RejectsUnsupportedSource(byte source) => Rejected(Session("a", "a", source), "UnsupportedSource");

    [Fact]
    public void RejectsAdaptiveAndMissingRegularReferences()
    {
        var adaptive = Session("a", "a");
        adaptive.Session.AdaptiveExerciseResultId = 42;
        Rejected(adaptive, "UnsupportedSource");
        var missing = Session("a", "a");
        missing.Session.UserResultId = null;
        Rejected(missing, "UnsupportedSource");
    }

    [Fact]
    public void RejectsInvalidProgressionAndExtraInputAfterSuccess()
    {
        var extra = Session("a", "a");
        extra.Events.Add(new TypingEvent { TypingSessionContextId = 1, SequenceNumber = 1,
            Position = 0, ExpectedCharacter = "a", ActualCharacter = "x" });
        Rejected(extra, "InvalidPositionProgression");
        var skipped = Session("ab", "ab");
        skipped.Events.RemoveAt(0);
        Rejected(skipped, "InvalidPositionProgression");
    }

    [Fact]
    public void RejectsForeignEventsAndNullEvents()
    {
        var foreign = Session("a", "a");
        foreign.Events[0].TypingSessionContextId = 2;
        Rejected(foreign, "EventSessionMismatch");
        var missing = Session("a", "a");
        missing.Events.Add(null!);
        Rejected(missing, "MissingEvent");
    }

    [Fact]
    public void RejectsDuplicateSessionsAndHandlesMissingSession()
    {
        var batch = new RegularTypingTelemetryBatch();
        batch.Sessions.Add(Session("a", "a"));
        batch.Sessions.Add(Session("a", "a"));
        batch.Sessions.Add(null!);
        batch.Sessions.Add(new RegularTypingSessionTelemetry());
        var result = new ErrorAnalyzer().Analyze(batch);
        Assert.All(result.Sessions, s => Assert.False(s.IsValid));
        Assert.All(result.Sessions.Take(2), s => Assert.Contains(s.Issues, i => i.Code == "DuplicateSession"));
        Assert.All(result.Sessions.Skip(2), s => Assert.Contains(s.Issues, i => i.Code == "MissingSession"));
    }

    [Fact]
    public void AllowsSequenceGapsAndIgnoresTimingWithoutMutatingInput()
    {
        var input = Session("ab", "ab");
        input.Events[0].SequenceNumber = 3;
        input.Events[1].SequenceNumber = 8;
        input.Events[0].ElapsedMs = 100;
        input.Events[1].ElapsedMs = 0;
        var first = Analyze(input);
        var second = Analyze(input);
        Assert.True(first.IsValid);
        Assert.Equal(first.Characters, second.Characters);
        Assert.Equal(first.Bigrams, second.Bigrams);
        Assert.Equal(new[] { 3, 8 }, input.Events.Select(e => e.SequenceNumber));
    }

    [Fact]
    public void EmptyBatchAndNullBatch()
    {
        Assert.Empty(new ErrorAnalyzer().Analyze(new RegularTypingTelemetryBatch()).Sessions);
        Assert.Throws<ArgumentNullException>(() => new ErrorAnalyzer().Analyze(null!));
    }
}
