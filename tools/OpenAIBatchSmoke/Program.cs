using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;
using TouchTypingTrainerBackend.Services.OpenAI;

// Gate before configuration, service resolution or any possible HTTP operation.
if (args.Length != 1 || !string.Equals(args[0], "--run-live", StringComparison.Ordinal))
{
    Console.WriteLine("Live execution is not enabled. Supply exactly --run-live to make one billable OpenAI request.");
    return 2;
}

using var cancellation = new CancellationTokenSource();
ConsoleCancelEventHandler cancelHandler = (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};
Console.CancelKeyPress += cancelHandler;
var diagnostics = new ConsoleBatchValidator();
try
{
    // The type belongs to the Backend assembly, so its UserSecretsId is used.
    var configuration = new ConfigurationBuilder()
        .AddUserSecrets<OpenAIBatchOptions>(optional: true)
        .AddEnvironmentVariables()
        .Build();
    var services = new ServiceCollection();
    services.AddSingleton<IBatchGenerationValidator>(diagnostics);
    services.AddOpenAIBatchGeneration(configuration);
    using var provider = services.BuildServiceProvider();

    // Resolving options invokes production validation without constructing the HTTP generator.
    var settings = provider.GetRequiredService<IOptions<OpenAIBatchOptions>>().Value;
    if (!string.Equals(settings.Endpoint, "https://api.openai.com/v1/responses", StringComparison.Ordinal))
    {
        Console.Error.WriteLine("Configuration rejected: only the official https://api.openai.com/v1/responses endpoint is permitted.");
        return 2;
    }

    static AdaptationTarget Target(string key) => new(key, .1, 10, 1, []);
    // The fourth target constructor argument is Errors, not a source count.
    var plan = new AdaptationPlan(2, "en", "1",
        [Target("e"), Target("h"), Target("t")], [Target("he"), Target("th")],
        [new(1, AdaptationExerciseType.IsolatedCharacters), new(2, AdaptationExerciseType.Combinations),
         new(3, AdaptationExerciseType.Words), new(4, AdaptationExerciseType.PracticalText)]);
    var allowed = "abcdefghijklmnopqrstuvwxyz ,.".Select(c => c.ToString()).ToArray();
    var request = BatchGenerationRequestMapper.Map(plan, allowed);
    var generator = provider.GetRequiredService<IBatchExerciseGenerator>();
    Console.WriteLine("Sending one live batch request. No retries will be made.");
    await generator.GenerateAsync(request, cancellation.Token);
    return 0;
}
catch (OptionsValidationException)
{
    Console.Error.WriteLine("Invalid OpenAI configuration. Check ApiKey, Model, Endpoint, RequestTimeoutSeconds and MaximumOutputTokens. Values are not displayed.");
    return 2;
}
catch (BatchGenerationException error)
{
    Console.Error.WriteLine($"Failure={error.Failure}" +
        (error.HttpStatusCode is int status ? $" HTTP={status}" : ""));
    if (error.Validation is not null && !ReferenceEquals(error.Validation, diagnostics.LastResult))
        ConsoleBatchValidator.PrintResult(error.Validation);
    return 1;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.Error.WriteLine("Cancelled. A request already received by OpenAI may still be processed and billed.");
    return 1;
}
catch (Exception)
{
    // Configuration/host failures can contain sensitive values; never print exception internals.
    Console.Error.WriteLine("Smoke test failed. Exception details are suppressed to protect sensitive configuration. No retry will be made.");
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancelHandler;
}

internal sealed class ConsoleBatchValidator : IBatchGenerationValidator
{
    private readonly BatchGenerationValidator inner = new();
    public BatchValidationResult? LastResult { get; private set; }

    public BatchValidationResult Validate(BatchGenerationRequest? request, BatchGenerationResponse? response)
    {
        var result = inner.Validate(request, response);
        if (response?.Exercises is not null)
        {
            foreach (var exercise in response.Exercises.OrderBy(e => e?.Order))
            {
                if (exercise is null) continue;
                var length = exercise.Text?.Length;
                var preferred = request is not null && length is int count
                    && count >= request.Length.PreferredMinimum && count <= request.Length.PreferredMaximum;
                Console.WriteLine($"{exercise.Order} {exercise.Type} | UTF-16: {length?.ToString() ?? "null"} | preferred: {(preferred ? "yes" : "no")}");
                Console.WriteLine(JsonSerializer.Serialize(exercise.Text));
            }
        }
        PrintResult(result);
        LastResult = result;
        return result;
    }

    internal static void PrintResult(BatchValidationResult result)
    {
        Console.WriteLine($"Validation: {(result.IsValid ? "PASS" : "FAIL")} | errors: {result.Errors.Count}");
        foreach (var error in result.Errors)
            Console.WriteLine($"order={error.ExerciseOrder?.ToString() ?? "batch"} code={error.Code} message={JsonSerializer.Serialize(error.Message)}");
    }
}
