using System.Text.Json;

namespace TouchTupingTrainerBackend.Tests.Services;

public class BatchGenerationTest
{
    private readonly BatchGenerationValidator validator = new();
    private static AdaptationTarget Target(string key) => new(key, .1, 10, 1, []);
    private static AdaptationPlan Plan(string[]? characters = null, string[]? bigrams = null) => new(2, "en", "1",
        (characters ?? ["a"]).Select(Target).ToArray(), (bigrams ?? ["ab"]).Select(Target).ToArray(),
        Enum.GetValues<AdaptationExerciseType>().Select((t, i) => new AdaptationExerciseSpecification(i + 1, t)).ToArray());
    private static BatchGenerationRequest Request(string[]? characters = null, string[]? bigrams = null,
        BatchLengthConstraints? length = null) => BatchGenerationRequestMapper.Map(Plan(characters, bigrams),
            ["a", "b", "c", " ", ".", ",", "é", "\u0301"], length);
    private static BatchGenerationResponse Response() => new("1",
    [
        new(1, AdaptationExerciseType.IsolatedCharacters, string.Join(" ", Enumerable.Repeat("a", 21))),
        new(2, AdaptationExerciseType.Combinations, string.Join(" ", Enumerable.Repeat("ab", 14))),
        new(3, AdaptationExerciseType.Words, string.Join(" ", Enumerable.Repeat("ab", 14))),
        new(4, AdaptationExerciseType.PracticalText, "ab" + new string('a', 38))
    ]);
    private BatchValidationResult ValidateText(int order, string text, BatchGenerationRequest? request = null)
    {
        var response = Response();
        return validator.Validate(request ?? Request(), response with
        { Exercises = response.Exercises.Select(e => e.Order == order ? e with { Text = text } : e).ToArray() });
    }

    [Fact]
    public void MappingIsDeterministicAndFrozen()
    {
        var plan = Plan(["b", "a"], ["ba", "ab"]);
        var allowed = new List<string> { "b", " ", "a" };
        var request = BatchGenerationRequestMapper.Map(plan, allowed);
        var reversed = BatchGenerationRequestMapper.Map(plan with
        { Characters = plan.Characters.Reverse().ToArray(), Bigrams = plan.Bigrams.Reverse().ToArray(),
            Exercises = plan.Exercises.Reverse().ToArray() }, allowed.AsEnumerable().Reverse().ToArray());
        var before = JsonSerializer.Serialize(request);
        Assert.Equal(before, JsonSerializer.Serialize(reversed));
        allowed.Clear();
        Assert.Equal(before, JsonSerializer.Serialize(request));
        Assert.Equal(new[] { 1, 2, 3, 4 }, request.Exercises.Select(e => e.Order));
        Assert.Equal(Enum.GetValues<AdaptationExerciseType>(), request.Exercises.Select(e => e.Type));
        Assert.Equal(new BatchLengthConstraints(), request.Length);
    }

    [Fact]
    public void CompleteValidBatchPassesWithoutMutation()
    {
        var response = Response();
        var before = JsonSerializer.Serialize(response);
        Assert.True(validator.Validate(Request(), response).IsValid);
        Assert.Equal(before, JsonSerializer.Serialize(response));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void PracticeGuidancePreservesFrozenTargetsAndCoverage(bool hasCharacters, bool hasBigrams)
    {
        string[] characters = hasCharacters ? ["a", "c"] : [];
        string[] bigrams = hasBigrams ? ["ab", "bc"] : [];
        var request = Request(characters, bigrams);
        var before = JsonSerializer.Serialize(request);
        var prompts = new TouchTypingTrainerBackend.Services.OpenAI.BatchGenerationPromptBuilder();
        using var input = JsonDocument.Parse(prompts.BuildInput(request));
        var json = input.RootElement;
        Assert.Equal(characters, json.GetProperty("targetCharacters").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(bigrams, json.GetProperty("targetBigrams").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(characters, request.Exercises[0].RequiredCharacters);
        Assert.Empty(request.Exercises[0].RequiredBigrams);
        Assert.Empty(request.Exercises[1].RequiredCharacters);
        Assert.Equal(bigrams, request.Exercises[1].RequiredBigrams);
        Assert.All(request.Exercises.Skip(2), stage =>
        {
            Assert.Equal(characters, stage.RequiredCharacters);
            Assert.Equal(bigrams, stage.RequiredBigrams);
        });
        Assert.Equal(before, JsonSerializer.Serialize(request));
    }

    [Fact]
    public void LowDensityRemainsValidBecausePracticeGuidanceAddsNoRejectionRules()
    {
        var request = Request(["a"], ["ab"]);
        var response = new BatchGenerationResponse("1",
        [
            new(1, AdaptationExerciseType.IsolatedCharacters, "a " + string.Join(" ", Enumerable.Repeat("c", 20))),
            new(2, AdaptationExerciseType.Combinations, "ab " + string.Join(" ", Enumerable.Repeat("cc", 13))),
            new(3, AdaptationExerciseType.Words, "ab " + string.Join(" ", Enumerable.Repeat("cc", 13))),
            new(4, AdaptationExerciseType.PracticalText, "ab" + new string('c', 38))
        ]);
        Assert.True(validator.Validate(request, response).IsValid);
    }

    [Theory]
    [InlineData(39, false)]
    [InlineData(40, true)]
    [InlineData(60, true)]
    [InlineData(80, true)]
    [InlineData(81, false)]
    public void InclusiveLengthBoundaries(int length, bool valid)
    {
        var result = ValidateText(4, "ab" + new string('a', length - 2));
        Assert.Equal(valid, result.IsValid);
        Assert.Equal(!valid, result.Errors.Any(e => e.Code == "TextLength"));
    }

    [Fact]
    public void SpacesAndCombiningCodeUnitsCountWithoutNormalization()
    {
        Assert.True(ValidateText(4, "ab" + new string(' ', 38)).IsValid);
        Assert.True(ValidateText(4, "ab" + string.Concat(Enumerable.Repeat("a\u0301", 19))).IsValid);
        Assert.True(ValidateText(4, "ab" + new string('é', 38)).IsValid);
        var surrogate = ValidateText(4, "ab" + string.Concat(Enumerable.Repeat("😀", 19)));
        Assert.DoesNotContain(surrogate.Errors, e => e.Code == "TextLength");
        Assert.Contains(surrogate.Errors, e => e.Code == "Surrogate");
    }

    [Fact]
    public void ConfigurableLengthsAndPreferredRangeAreGuidance()
    {
        var request = Request(length: new(2, 100, 10, 20));
        Assert.True(ValidateText(4, "ab", request).IsValid);
        Assert.True(ValidateText(4, "ab" + new string('a', 98), request).IsValid);
    }

    [Fact]
    public void MissingDuplicateAndWrongSlotsRejectBatch()
    {
        var response = Response();
        var missing = validator.Validate(Request(), response with { Exercises = response.Exercises.Take(3).ToArray() });
        Assert.Contains(missing.Errors, e => e.Code == "ExerciseCount");
        Assert.Contains(missing.Errors, e => e.ExerciseOrder == 4 && e.Code == "MissingOrder");
        var duplicate = validator.Validate(Request(), response with
        { Exercises = response.Exercises.Select(e => e.Order == 4 ? e with { Order = 1 } : e).ToArray() });
        Assert.Contains(duplicate.Errors, e => e.Code == "DuplicateOrder");
        Assert.Contains(duplicate.Errors, e => e.Code == "ExerciseType");
        var outside = validator.Validate(Request(), response with
        { Exercises = response.Exercises.Select(e => e.Order == 4 ? e with { Order = 5 } : e).ToArray() });
        Assert.Contains(outside.Errors, e => e.Code == "InvalidOrder");
    }

    [Theory]
    [InlineData("x", "UnsupportedCharacter")]
    [InlineData("\t", "Whitespace")]
    [InlineData("\n", "Whitespace")]
    [InlineData("!", "Punctuation")]
    public void PolicyViolationsHaveActionableCodes(string suffix, string code) =>
        Assert.Contains(ValidateText(4, "ab" + new string('a', 38) + suffix).Errors,
            e => e.ExerciseOrder == 4 && e.Code == code);

    [Fact]
    public void UnpairedSurrogateIsRejected() => Assert.Contains(
        ValidateText(4, "ab" + new string('a', 38) + '\ud800').Errors, e => e.Code == "Surrogate");

    [Fact]
    public void GeneratedJsonCannotOverrideBackendMetadata() => Assert.Throws<JsonException>(() =>
        JsonSerializer.Deserialize<BatchGenerationResponse>("""
            {"ContractVersion":"1","Exercises":[],"TargetCharacters":["x"]}
            """));

    [Fact]
    public void PunctuationIsExplicitAndStageSpecific()
    {
        Assert.True(ValidateText(4, "ab" + new string('a', 37) + ".").IsValid);
        Assert.Contains(ValidateText(3, "ab" + new string('a', 37) + ".").Errors, e => e.Code == "Structure");
    }

    [Theory]
    [InlineData(1, "aa aa aa aa aa aa aa aa aa aa aa aa aa aa", "Structure")]
    [InlineData(2, "a a a a a a a a a a a a a a a a a a a a a", "Structure")]
    [InlineData(3, "ab  ab ab ab ab ab ab ab ab ab ab ab ab ab", "Structure")]
    [InlineData(1, "b b b b b b b b b b b b b b b b b b b b b", "CharacterCoverage")]
    [InlineData(2, "ba ba ba ba ba ba ba ba ba ba ba ba ba ba", "BigramCoverage")]
    public void StructureAndCoverageAreSeparate(int order, string text, string code) =>
        Assert.Contains(ValidateText(order, text).Errors, e => e.Code == code && e.ExerciseOrder == order);

    [Fact]
    public void BigramRequiresAdjacencyNotSeparatedCharacters()
    {
        Assert.Contains(ValidateText(4, "a b" + new string('a', 37)).Errors, e => e.Code == "BigramCoverage");
        Assert.True(ValidateText(4, "ab" + new string('a', 38)).IsValid);
    }

    [Fact]
    public void EmptyCategoriesDoNotInventCoverage()
    {
        var request = Request([], []);
        Assert.All(request.Exercises, e => { Assert.Empty(e.RequiredCharacters); Assert.Empty(e.RequiredBigrams); });
        Assert.True(validator.Validate(request, Response()).IsValid);
        Assert.Empty(Request([], ["ab"]).Exercises[0].RequiredCharacters);
        Assert.Empty(Request(["a"], []).Exercises[1].RequiredBigrams);
    }

    [Fact]
    public void UnrepresentableTargetsAreRequiredOnlyInApplicableStages()
    {
        var request = Request([" ", "."], ["a ", "a."]);
        Assert.Equal(new[] { "." }, request.Exercises[0].RequiredCharacters);
        Assert.Equal(new[] { "a." }, request.Exercises[1].RequiredBigrams);
        Assert.Empty(request.Exercises[2].RequiredCharacters);
        Assert.Empty(request.Exercises[2].RequiredBigrams);
        Assert.Equal(2, request.Exercises[3].RequiredCharacters.Count);
        Assert.Equal(2, request.Exercises[3].RequiredBigrams.Count);
    }

    [Fact]
    public void MalformedResponseAndVersionsProduceErrors()
    {
        Assert.False(validator.Validate(null, null).IsValid);
        Assert.False(validator.Validate(Request(), null).IsValid);
        Assert.Contains(validator.Validate(Request(), new("2", null!)).Errors, e => e.Code == "ContractVersion");
        Assert.Contains(validator.Validate(Request(), new("1", null!)).Errors, e => e.Code == "MissingExercises");
        Assert.Contains(validator.Validate(Request(), new("1", [null!])).Errors, e => e.Code == "MissingExercise");
        Assert.Contains(ValidateText(1, null!).Errors, e => e.Code == "EmptyText");
        Assert.Contains(ValidateText(1, "").Errors, e => e.Code == "EmptyText");
    }

    [Fact]
    public void EvaluatesWholeBatchAndRejectsOnAnyError()
    {
        var response = Response() with { Exercises = Response().Exercises.Select(e => e with { Text = "!" }).ToArray() };
        var result = validator.Validate(Request(), response);
        Assert.False(result.IsValid);
        Assert.All(new[] { 1, 2, 3, 4 }, order => Assert.Contains(result.Errors, e => e.ExerciseOrder == order));
        Assert.True(result.Errors.Count > 4);
        Assert.False(ValidateText(4, "bad").IsValid);
    }

    [Fact]
    public void MappingRejectsInvalidPolicyPlanAndConstraints()
    {
        Assert.Throws<ArgumentException>(() => BatchGenerationRequestMapper.Map(Plan(), ["a", "b"]));
        Assert.Throws<ArgumentException>(() => BatchGenerationRequestMapper.Map(Plan(), ["a", " ", "\t"]));
        Assert.Throws<ArgumentException>(() => BatchGenerationRequestMapper.Map(Plan(), ["a", " "]));
        Assert.Throws<ArgumentException>(() => Request(length: new(80, 40)));
        Assert.Throws<ArgumentException>(() => BatchGenerationRequestMapper.Map(Plan() with { Exercises = [] }, ["a", "b", " "]));
        Assert.Throws<ArgumentException>(() => BatchGenerationRequestMapper.Map(Plan() with { StrategyVersion = "2" }, ["a", "b", " "]));
    }

    [Fact]
    public void NoExternalDependencies() => Assert.Empty(Assert.Single(typeof(BatchGenerationValidator).GetConstructors()).GetParameters());
}
