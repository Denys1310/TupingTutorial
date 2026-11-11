using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services.OpenAI;

/// <summary>One nonstreaming Responses POST; no retries, repair requests or fallback models.</summary>
public sealed class OpenAIBatchExerciseGenerator : IBatchExerciseGenerator
{
    private readonly HttpClient http;
    private readonly IBatchGenerationValidator validator;
    private readonly BatchGenerationPromptBuilder prompts;
    private readonly OpenAIBatchOptions settings;

    public OpenAIBatchExerciseGenerator(HttpClient http, IOptions<OpenAIBatchOptions> options,
        BatchGenerationPromptBuilder prompts, IBatchGenerationValidator validator)
    {
        this.http = http;
        this.validator = validator;
        this.prompts = prompts;
        var value = options.Value;
        var validation = new OpenAIBatchOptionsValidator().Validate(null, value);
        if (validation.Failed)
            throw new OptionsValidationException(OpenAIBatchOptions.SectionName, typeof(OpenAIBatchOptions), validation.Failures);
        settings = new()
        {
            ApiKey = value.ApiKey, Model = value.Model, Endpoint = value.Endpoint,
            RequestTimeoutSeconds = value.RequestTimeoutSeconds, MaximumOutputTokens = value.MaximumOutputTokens
        };
    }

    public async Task<BatchGenerationResponse> GenerateAsync(BatchGenerationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var payload = new Dictionary<string, object>
        {
            ["model"] = settings.Model,
            ["instructions"] = prompts.Instructions,
            ["input"] = prompts.BuildInput(request),
            ["store"] = false,
            ["stream"] = false,
            ["text"] = new { format = new { type = "json_schema", name = "adaptive_exercise_batch",
                strict = true, schema = OpenAIBatchWireContract.Schema } }
        };
        if (settings.MaximumOutputTokens is int tokens) payload["max_output_tokens"] = tokens;
        using var message = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        message.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.RequestTimeoutSeconds));
        try
        {
            using var response = await http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                var failure = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => BatchGenerationFailure.Authentication,
                    HttpStatusCode.TooManyRequests => BatchGenerationFailure.RateLimited,
                    HttpStatusCode.RequestTimeout => BatchGenerationFailure.Timeout,
                    _ => BatchGenerationFailure.ProviderError
                };
                // Do not read or propagate provider error bodies or reason phrases.
                throw new BatchGenerationException(failure, (int)response.StatusCode);
            }
            var body = await response.Content.ReadAsStringAsync(timeout.Token);
            var batch = OpenAIBatchWireContract.Parse(ReadOutput(body));
            timeout.Token.ThrowIfCancellationRequested();
            var result = validator.Validate(request, batch);
            timeout.Token.ThrowIfCancellationRequested();
            if (!result.IsValid) throw new BatchGenerationException(BatchGenerationFailure.ValidationFailed, validation: result);
            return batch;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException("Batch generation was cancelled.", cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw new BatchGenerationException(BatchGenerationFailure.Timeout);
        }
        catch (HttpRequestException)
        {
            throw new BatchGenerationException(BatchGenerationFailure.Network);
        }
        catch (IOException)
        {
            throw new BatchGenerationException(BatchGenerationFailure.Network);
        }
        catch (JsonException)
        {
            throw new BatchGenerationException(BatchGenerationFailure.InvalidJson);
        }
        catch (InvalidOperationException)
        {
            throw new BatchGenerationException(BatchGenerationFailure.UnexpectedResponse);
        }
    }

    private static string ReadOutput(string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object) Fail(BatchGenerationFailure.UnexpectedResponse);
        var status = StringField(root, "status");
        if (status == "incomplete") Fail(BatchGenerationFailure.IncompleteOutput);
        if (status == "failed" || (root.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null))
            Fail(BatchGenerationFailure.ProviderError);
        if (status != "completed") Fail(BatchGenerationFailure.UnexpectedResponse);
        if (!root.TryGetProperty("output", out var output) || output.ValueKind == JsonValueKind.Null)
            Fail(BatchGenerationFailure.MissingOutput);
        if (output.ValueKind != JsonValueKind.Array) Fail(BatchGenerationFailure.UnexpectedResponse);
        var texts = new List<string>();
        var messages = 0;
        foreach (var item in output.EnumerateArray())
        {
            var type = StringField(item, "type");
            if (type == "reasoning") continue;
            if (type != "message" || StringField(item, "role") != "assistant") Fail(BatchGenerationFailure.UnexpectedResponse);
            messages++;
            if (StringField(item, "status") != "completed") Fail(BatchGenerationFailure.IncompleteOutput);
            if (!item.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
                Fail(BatchGenerationFailure.UnexpectedResponse);
            foreach (var part in content.EnumerateArray())
            {
                var contentType = StringField(part, "type");
                if (contentType == "refusal") Fail(BatchGenerationFailure.Refusal);
                if (contentType != "output_text") Fail(BatchGenerationFailure.UnexpectedResponse);
                texts.Add(StringField(part, "text"));
            }
        }
        if (texts.Count == 0 || texts.All(string.IsNullOrWhiteSpace)) Fail(BatchGenerationFailure.MissingOutput);
        if (messages != 1 || texts.Count != 1) Fail(BatchGenerationFailure.UnexpectedResponse);
        return texts[0];
    }

    private static string StringField(JsonElement value, string name)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty(name, out var field)
            || field.ValueKind != JsonValueKind.String) Fail(BatchGenerationFailure.UnexpectedResponse);
        return value.GetProperty(name).GetString()!;
    }

    private static void Fail(BatchGenerationFailure failure) => throw new BatchGenerationException(failure);
}
