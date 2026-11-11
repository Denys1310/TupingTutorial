using Microsoft.Extensions.Options;

namespace TouchTypingTrainerBackend.Services.OpenAI;

public static class OpenAIBatchServiceCollectionExtensions
{
    public static IServiceCollection AddOpenAIBatchGeneration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpenAIBatchOptions>().Bind(configuration.GetSection(OpenAIBatchOptions.SectionName));
        services.AddSingleton<IValidateOptions<OpenAIBatchOptions>, OpenAIBatchOptionsValidator>();
        services.AddSingleton<BatchGenerationPromptBuilder>();
        // Options validate on first generator resolution, allowing unrelated features to run without an API key.
        services.AddHttpClient<IBatchExerciseGenerator, OpenAIBatchExerciseGenerator>(client =>
            client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false })
            .RemoveAllLoggers();
        // No SDK, resilience/retry handler, automatic redirects, polling, fallback or repair call.
        return services;
    }
}
