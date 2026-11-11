using Microsoft.Extensions.Options;

namespace TouchTypingTrainerBackend.Services.OpenAI;

public sealed class OpenAIBatchOptions
{
    public const string SectionName = "OpenAI";
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
    /// <summary>Full Responses endpoint, not an API base URL.</summary>
    public string Endpoint { get; set; } = "https://api.openai.com/v1/responses";
    public double RequestTimeoutSeconds { get; set; } = 60;
    public int? MaximumOutputTokens { get; set; } = 2048;
}

public sealed class OpenAIBatchOptionsValidator : IValidateOptions<OpenAIBatchOptions>
{
    public ValidateOptionsResult Validate(string? name, OpenAIBatchOptions options)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(options.ApiKey) || options.ApiKey.Any(c => c <= ' ' || c > '~'))
            errors.Add("OpenAI:ApiKey is required and must be a printable token without whitespace.");
        if (string.IsNullOrWhiteSpace(options.Model) || options.Model.Any(char.IsWhiteSpace))
            errors.Add("OpenAI:Model is required and must identify a Responses/Structured Outputs compatible model.");
        if (!double.IsFinite(options.RequestTimeoutSeconds) || options.RequestTimeoutSeconds <= 0
            || options.RequestTimeoutSeconds > 3600)
            errors.Add("OpenAI:RequestTimeoutSeconds must be greater than zero and at most 3600.");
        if (options.MaximumOutputTokens is <= 0)
            errors.Add("OpenAI:MaximumOutputTokens must be positive or null to omit the limit.");
        if (!Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(endpoint.UserInfo) || !string.IsNullOrEmpty(endpoint.Query) || !string.IsNullOrEmpty(endpoint.Fragment))
            errors.Add("OpenAI:Endpoint must be an absolute HTTPS Responses URL without credentials, query or fragment.");
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
