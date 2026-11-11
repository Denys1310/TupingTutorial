namespace TouchTypingTrainerBackend.Models;

public enum BatchGenerationFailure
{
    Authentication, RateLimited, Timeout, Network, ProviderError, IncompleteOutput,
    Refusal, MissingOutput, InvalidJson, UnexpectedResponse, ValidationFailed
}

/// <summary>Safe diagnostics only: never contains provider bodies, prompts, keys or transport exceptions.</summary>
public sealed class BatchGenerationException : Exception
{
    public BatchGenerationFailure Failure { get; }
    public int? HttpStatusCode { get; }
    public BatchValidationResult? Validation { get; }

    public BatchGenerationException(BatchGenerationFailure failure, int? httpStatusCode = null,
        BatchValidationResult? validation = null) : base($"Batch generation failed: {failure}.")
    {
        Failure = failure;
        HttpStatusCode = httpStatusCode;
        Validation = validation;
    }
}
