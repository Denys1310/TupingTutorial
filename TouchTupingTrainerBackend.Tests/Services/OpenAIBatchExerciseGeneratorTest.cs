using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Services.OpenAI;

namespace TouchTupingTrainerBackend.Tests.Services;

public class OpenAIBatchExerciseGeneratorTest
{
    private const string FakeKey = "test-only-credential-never-real";
    private static readonly JsonSerializerOptions WireJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter<AdaptationExerciseType>(allowIntegerValues: false) }
    };

    private static BatchGenerationRequest Request()
    {
        var plan = new AdaptationPlan(2, "en", "1", [new("a", .1, 10, 1, [])], [new("ab", .1, 10, 1, [])],
            Enum.GetValues<AdaptationExerciseType>().Select((type, index) => new AdaptationExerciseSpecification(index + 1, type)).ToArray());
        return BatchGenerationRequestMapper.Map(plan, ["a", "b", " ", "."]);
    }

    private static BatchGenerationResponse ValidBatch() => new("1",
    [
        new(1, AdaptationExerciseType.IsolatedCharacters, string.Join(" ", Enumerable.Repeat("a", 29))),
        new(2, AdaptationExerciseType.Combinations, string.Join(" ", Enumerable.Repeat("ab", 19))),
        new(3, AdaptationExerciseType.Words, string.Join(" ", Enumerable.Repeat("ab", 19))),
        new(4, AdaptationExerciseType.PracticalText, "ab" + new string('a', 54))
    ]);

    private static string Completed(string? text = null) => JsonSerializer.Serialize(new
    {
        status = "completed",
        output = new object[]
        {
            new { type = "reasoning", summary = Array.Empty<object>() },
            new { type = "message", role = "assistant", status = "completed",
                content = new[] { new { type = "output_text", text = text ?? JsonSerializer.Serialize(ValidBatch(), WireJson) } } }
        }
    });

    private static HttpResponseMessage Reply(string body, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class Transport : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? Body { get; private set; }
        public string? Authorization { get; private set; }
        public Uri? Address { get; private set; }
        public HttpMethod? Method { get; private set; }
        public Func<CancellationToken, Task<HttpResponseMessage>> Respond { get; init; } = _ => Task.FromResult(Reply(Completed()));
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            Body = await request.Content!.ReadAsStringAsync(token);
            Authorization = request.Headers.Authorization?.ToString();
            Address = request.RequestUri;
            Method = request.Method;
            return await Respond(token);
        }
    }

    private static OpenAIBatchOptions Settings() => new() { ApiKey = FakeKey, Model = "gpt-4.1-mini" };
    private static OpenAIBatchExerciseGenerator Generator(HttpClient client, OpenAIBatchOptions? settings = null,
        IBatchGenerationValidator? validator = null) => new(client, Options.Create(settings ?? Settings()),
            new BatchGenerationPromptBuilder(), validator ?? new BatchGenerationValidator());

    [Fact]
    public async Task SendsOneResponsesRequestWithStrictSchemaAndConfiguredModel()
    {
        using var transport = new Transport();
        using var client = new HttpClient(transport);
        var settings = Settings();
        settings.Model = "configured-compatible-model";
        settings.MaximumOutputTokens = 1234;
        var original = Request();
        var check = new Mock<IBatchGenerationValidator>(MockBehavior.Strict);
        check.Setup(v => v.Validate(original, It.IsAny<BatchGenerationResponse>()))
            .Returns((BatchGenerationRequest request, BatchGenerationResponse response) => new BatchGenerationValidator().Validate(request, response));
        var result = await Generator(client, settings, check.Object).GenerateAsync(original);
        Assert.Equal(4, result.Exercises.Count);
        Assert.Equal(Enum.GetValues<AdaptationExerciseType>(), result.Exercises.Select(e => e.Type));
        Assert.Equal(1, transport.Calls);
        Assert.Equal(HttpMethod.Post, transport.Method);
        Assert.Equal("https://api.openai.com/v1/responses", transport.Address!.AbsoluteUri);
        Assert.Equal($"Bearer {FakeKey}", transport.Authorization);
        using var document = JsonDocument.Parse(transport.Body!);
        var root = document.RootElement;
        Assert.Equal(new BatchGenerationPromptBuilder().Instructions, root.GetProperty("instructions").GetString());
        Assert.Equal(settings.Model, root.GetProperty("model").GetString());
        Assert.Equal(1234, root.GetProperty("max_output_tokens").GetInt32());
        Assert.False(root.GetProperty("store").GetBoolean());
        Assert.False(root.GetProperty("stream").GetBoolean());
        Assert.False(root.TryGetProperty("tools", out _));
        var format = root.GetProperty("text").GetProperty("format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        Assert.True(format.GetProperty("strict").GetBoolean());
        var schema = format.GetProperty("schema");
        Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal(new[] { "contractVersion", "exercises" }, schema.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
        var exercises = schema.GetProperty("properties").GetProperty("exercises");
        Assert.Equal(4, exercises.GetProperty("minItems").GetInt32());
        Assert.Equal(4, exercises.GetProperty("maxItems").GetInt32());
        var item = exercises.GetProperty("items");
        Assert.False(item.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal(new[] { "order", "type", "text" }, item.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal(Enum.GetNames<AdaptationExerciseType>(), item.GetProperty("properties").GetProperty("type")
            .GetProperty("enum").EnumerateArray().Select(e => e.GetString()));
        using var input = JsonDocument.Parse(root.GetProperty("input").GetString()!);
        Assert.Equal("IsolatedCharacters", input.RootElement.GetProperty("exercises")[0].GetProperty("type").GetString());
        Assert.DoesNotContain(FakeKey, transport.Body!);
        Assert.DoesNotContain("telemetry", root.GetProperty("input").GetString()!, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("userId", transport.Body!);
        check.Verify(v => v.Validate(original, It.IsAny<BatchGenerationResponse>()), Times.Once);
    }

    [Fact]
    public void PromptIsDeterministicAndUsesFrozenConstraints()
    {
        var prompts = new BatchGenerationPromptBuilder();
        Assert.Equal(prompts.BuildInput(Request()), prompts.BuildInput(Request()));
        Assert.Contains("UTF-16", prompts.Instructions);
        Assert.Contains("55-60", prompts.Instructions);
        Assert.Contains("requiredBigrams", prompts.Instructions);
        using var input = JsonDocument.Parse(prompts.BuildInput(Request()));
        Assert.Equal(40, input.RootElement.GetProperty("length").GetProperty("minimum").GetInt32());
        Assert.Equal(80, input.RootElement.GetProperty("length").GetProperty("maximum").GetInt32());
        Assert.Equal(55, input.RootElement.GetProperty("length").GetProperty("preferredMinimum").GetInt32());
        Assert.Equal(60, input.RootElement.GetProperty("length").GetProperty("preferredMaximum").GetInt32());
    }

    [Theory]
    [InlineData("Required coverage is the minimum acceptable presence")]
    [InlineData("Repeated practice of selected targets is the primary objective")]
    [InlineData("subordinate to all hard constraints")]
    [InlineData("constituent characters of global targetBigrams")]
    [InlineData("deduplicate the character set")]
    [InlineData("repeatedly mix their order")]
    [InlineData("exact required bigrams the clear majority")]
    [InlineData("repeat every applicable target bigram")]
    [InlineData("reversed bigrams or shared constituent characters do not count")]
    [InlineData("most word tokens to contain at least one exact required bigram")]
    [InlineData("meaningful real words in the requested language")]
    [InlineData("preserving all required character coverage")]
    [InlineData("coherent, grammatically correct, readable text")]
    [InlineData("Allow connecting words without targets")]
    [InlineData("meaningless repetition, and unnatural constructions")]
    [InlineData("With no target bigrams, repeatedly practice the selected character targets")]
    [InlineData("without inventing bigram targets")]
    [InlineData("prioritize words containing applicable selected targetCharacters")]
    [InlineData("Distribute repetition across applicable selected targets")]
    [InlineData("array order as ranking priority")]
    [InlineData("Empty coverage lists impose no mandatory coverage")]
    [InlineData("Do not force stage-inapplicable targets")]
    [InlineData("one-character tokens separated by single spaces")]
    [InlineData("two-character tokens separated by single spaces")]
    [InlineData("Use only allowedCharacters")]
    [InlineData("Only ASCII space is permitted whitespace")]
    [InlineData("Include each requiredCharacters and requiredBigrams entry at least once")]
    [InlineData("Return only the structured JSON response")]
    public void PromptCommunicatesFocusedPracticeWithoutWeakeningConstraints(string instruction) =>
        Assert.Contains(instruction, new BatchGenerationPromptBuilder().Instructions);

    [Fact]
    public async Task OptionalTokenLimitAndCustomEndpointAreHonored()
    {
        using var transport = new Transport();
        using var client = new HttpClient(transport);
        var settings = Settings();
        settings.MaximumOutputTokens = null;
        settings.Endpoint = "https://api.example.test/v1/responses";
        await Generator(client, settings).GenerateAsync(Request());
        Assert.Equal(settings.Endpoint, transport.Address!.AbsoluteUri);
        using var body = JsonDocument.Parse(transport.Body!);
        Assert.False(body.RootElement.TryGetProperty("max_output_tokens", out _));
    }

    [Fact]
    public async Task RejectsInvalidBatchWithAllValidatorErrorsWithoutRepair()
    {
        var invalid = ValidBatch() with { Exercises = ValidBatch().Exercises.Select(e => e with { Text = "bad!" }).ToArray() };
        using var transport = new Transport { Respond = _ => Task.FromResult(Reply(Completed(JsonSerializer.Serialize(invalid, WireJson)))) };
        using var client = new HttpClient(transport);
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => Generator(client).GenerateAsync(Request()));
        Assert.Equal(BatchGenerationFailure.ValidationFailed, error.Failure);
        Assert.NotNull(error.Validation);
        Assert.False(error.Validation!.IsValid);
        Assert.All(new[] { 1, 2, 3, 4 }, order => Assert.Contains(error.Validation.Errors, e => e.ExerciseOrder == order));
        Assert.Equal(1, transport.Calls);
    }

    public static IEnumerable<object[]> BadResponses()
    {
        yield return ["not json", BatchGenerationFailure.InvalidJson];
        yield return ["null", BatchGenerationFailure.UnexpectedResponse];
        yield return ["{}", BatchGenerationFailure.UnexpectedResponse];
        yield return ["{\"status\":\"completed\",\"output\":[]}", BatchGenerationFailure.MissingOutput];
        yield return ["{\"status\":\"completed\"}", BatchGenerationFailure.MissingOutput];
        yield return ["{\"status\":\"completed\",\"output\":{}}", BatchGenerationFailure.UnexpectedResponse];
        yield return ["{\"status\":\"incomplete\"}", BatchGenerationFailure.IncompleteOutput];
        yield return ["{\"status\":\"failed\",\"error\":{\"message\":\"" + FakeKey + "\"}}", BatchGenerationFailure.ProviderError];
        yield return ["{\"status\":\"completed\",\"output\":[{\"type\":\"message\",\"role\":\"assistant\",\"status\":\"completed\",\"content\":[{\"type\":\"refusal\",\"refusal\":\"" + FakeKey + "\"}]}]}", BatchGenerationFailure.Refusal];
        yield return [Completed("{"), BatchGenerationFailure.InvalidJson];
        yield return [Completed("{}"), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed("{\"contractVersion\":\"1\",\"exercises\":[{\"order\":1,\"text\":\"a\"}]}"), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed("{\"contractVersion\":\"1\",\"exercises\":[{\"order\":1,\"type\":0,\"text\":\"a\"}]}"), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed(JsonSerializer.Serialize(ValidBatch())), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed(JsonSerializer.Serialize(ValidBatch(), WireJson).Replace("IsolatedCharacters", "isolatedcharacters")), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed("{\"contractVersion\":\"1\",\"exercises\":[],\"targets\":[]}"), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed("{\"contractVersion\":\"1\",\"contractVersion\":\"1\",\"exercises\":[]}"), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed().Replace("\"type\":\"output_text\"", "\"type\":\"unknown\""), BatchGenerationFailure.UnexpectedResponse];
        yield return [Completed().Replace("\"status\":\"completed\",\"content\"", "\"status\":\"incomplete\",\"content\""), BatchGenerationFailure.IncompleteOutput];
        yield return [Completed(JsonSerializer.Serialize(ValidBatch() with { ContractVersion = "2" }, WireJson)), BatchGenerationFailure.ValidationFailed];
    }

    [Theory]
    [MemberData(nameof(BadResponses))]
    public async Task RejectsMalformedMissingIncompleteAndRefusedOutput(string body, BatchGenerationFailure expected)
    {
        using var transport = new Transport { Respond = _ => Task.FromResult(Reply(body)) };
        using var client = new HttpClient(transport);
        var check = new Mock<IBatchGenerationValidator>(MockBehavior.Strict);
        check.Setup(v => v.Validate(It.IsAny<BatchGenerationRequest>(), It.IsAny<BatchGenerationResponse>()))
            .Returns((BatchGenerationRequest request, BatchGenerationResponse response) => new BatchGenerationValidator().Validate(request, response));
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => Generator(client, validator: check.Object).GenerateAsync(Request()));
        Assert.Equal(expected, error.Failure);
        Assert.DoesNotContain(FakeKey, error.ToString());
        Assert.Null(error.InnerException);
        Assert.Equal(1, transport.Calls);
        if (expected != BatchGenerationFailure.ValidationFailed)
            check.Verify(v => v.Validate(It.IsAny<BatchGenerationRequest>(), It.IsAny<BatchGenerationResponse>()), Times.Never);
    }

    [Theory]
    [InlineData(401, BatchGenerationFailure.Authentication)]
    [InlineData(403, BatchGenerationFailure.Authentication)]
    [InlineData(429, BatchGenerationFailure.RateLimited)]
    [InlineData(408, BatchGenerationFailure.Timeout)]
    [InlineData(500, BatchGenerationFailure.ProviderError)]
    [InlineData(400, BatchGenerationFailure.ProviderError)]
    [InlineData(307, BatchGenerationFailure.ProviderError)]
    public async Task HttpFailuresAreSanitizedAndNeverRetried(int status, BatchGenerationFailure expected)
    {
        using var transport = new Transport { Respond = _ => Task.FromResult(Reply(FakeKey, (HttpStatusCode)status)) };
        using var client = new HttpClient(transport);
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => Generator(client).GenerateAsync(Request()));
        Assert.Equal(expected, error.Failure);
        Assert.Equal(status, error.HttpStatusCode);
        Assert.DoesNotContain(FakeKey, error.ToString());
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task TimeoutCancelsTransportWithoutRetry()
    {
        using var transport = new Transport { Respond = async token =>
        { await Task.Delay(Timeout.Infinite, token); return Reply(Completed()); } };
        using var client = new HttpClient(transport);
        var settings = Settings();
        settings.RequestTimeoutSeconds = .02;
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => Generator(client, settings).GenerateAsync(Request()));
        Assert.Equal(BatchGenerationFailure.Timeout, error.Failure);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task CallerCancellationIsPreservedAndSanitized()
    {
        using var cancellation = new CancellationTokenSource();
        using var transport = new Transport { Respond = token =>
        { cancellation.Cancel(); token.ThrowIfCancellationRequested(); return Task.FromResult(Reply(Completed())); } };
        using var client = new HttpClient(transport);
        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Generator(client).GenerateAsync(Request(), cancellation.Token));
        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.DoesNotContain(FakeKey, error.ToString());
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public async Task PreCancelledOperationDoesNotSend()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        using var transport = new Transport();
        using var client = new HttpClient(transport);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Generator(client).GenerateAsync(Request(), cancellation.Token));
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public async Task NetworkErrorsDoNotExposeTransportMessages()
    {
        using var transport = new Transport { Respond = _ => throw new HttpRequestException(FakeKey) };
        using var client = new HttpClient(transport);
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => Generator(client).GenerateAsync(Request()));
        Assert.Equal(BatchGenerationFailure.Network, error.Failure);
        Assert.DoesNotContain(FakeKey, error.ToString());
        Assert.Null(error.InnerException);
        Assert.Equal(1, transport.Calls);
    }

    [Fact]
    public void InvalidConfigurationFailsBeforeAnyRequestWithoutEchoingValues()
    {
        using var transport = new Transport();
        using var client = new HttpClient(transport);
        var configurations = new OpenAIBatchOptions[]
        {
            new() { Model = "gpt-4.1-mini" }, new() { ApiKey = FakeKey },
            new() { ApiKey = FakeKey + "\n", Model = "valid" },
            new() { ApiKey = FakeKey, Model = "valid", RequestTimeoutSeconds = 0 },
            new() { ApiKey = FakeKey, Model = "valid", RequestTimeoutSeconds = double.NaN },
            new() { ApiKey = FakeKey, Model = "valid", MaximumOutputTokens = 0 },
            new() { ApiKey = FakeKey, Model = "valid", Endpoint = "http://api.example.test/responses" },
            new() { ApiKey = FakeKey, Model = "valid", Endpoint = "https://api.example.test/?key=" + FakeKey }
        };
        foreach (var settings in configurations)
        {
            var error = Assert.Throws<OptionsValidationException>(() => Generator(client, settings));
            Assert.Contains("OpenAI:", error.Message);
            Assert.DoesNotContain(FakeKey, error.ToString());
        }
        Assert.Equal(0, transport.Calls);
    }

    [Fact]
    public void DependencyInjectionBindsConfigurationAndDefersRequiredKeyValidation()
    {
        var values = new Dictionary<string, string?> { ["OpenAI:ApiKey"] = FakeKey,
            ["OpenAI:Model"] = "gpt-4.1-mini", ["OpenAI:MaximumOutputTokens"] = "1024" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddTransient<IBatchGenerationValidator, BatchGenerationValidator>();
        services.AddOpenAIBatchGeneration(configuration);
        using var provider = services.BuildServiceProvider();
        Assert.IsType<OpenAIBatchExerciseGenerator>(provider.GetRequiredService<IBatchExerciseGenerator>());
        Assert.Equal(1024, provider.GetRequiredService<IOptions<OpenAIBatchOptions>>().Value.MaximumOutputTokens);
        var missing = new ServiceCollection();
        missing.AddTransient<IBatchGenerationValidator, BatchGenerationValidator>();
        missing.AddOpenAIBatchGeneration(new ConfigurationBuilder().Build());
        using var missingProvider = missing.BuildServiceProvider();
        Assert.Throws<OptionsValidationException>(() => missingProvider.GetRequiredService<IBatchExerciseGenerator>());
    }

    private sealed class CapturedLogs : ILoggerProvider
    {
        public List<string> Messages { get; } = [];
        public ILogger CreateLogger(string categoryName) => new Capture(Messages);
        public void Dispose() { }
        private sealed class Capture(List<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) => messages.Add(formatter(state, exception) + exception);
        }
    }

    [Fact]
    public async Task RegisteredHttpClientDoesNotLogCredentialsOrProviderBodies()
    {
        using var logs = new CapturedLogs();
        using var transport = new Transport { Respond = _ => Task.FromResult(Reply(FakeKey, HttpStatusCode.Unauthorized)) };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["OpenAI:ApiKey"] = FakeKey, ["OpenAI:Model"] = "gpt-4.1-mini" }).Build();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        services.AddTransient<IBatchGenerationValidator, BatchGenerationValidator>();
        services.AddOpenAIBatchGeneration(configuration);
        services.AddHttpClient(nameof(IBatchExerciseGenerator)).ConfigurePrimaryHttpMessageHandler(() => transport);
        using var provider = services.BuildServiceProvider();
        var generator = provider.GetRequiredService<IBatchExerciseGenerator>();
        var error = await Assert.ThrowsAsync<BatchGenerationException>(() => generator.GenerateAsync(Request()));
        Assert.Equal(BatchGenerationFailure.Authentication, error.Failure);
        Assert.Equal(1, transport.Calls);
        Assert.All(logs.Messages, line => Assert.DoesNotContain(FakeKey, line));
        Assert.DoesNotContain(logs.Messages, line => line.Contains("Sending HTTP request", StringComparison.Ordinal));
    }
}
