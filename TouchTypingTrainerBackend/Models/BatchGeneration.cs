using System.Text.Json.Serialization;

namespace TouchTypingTrainerBackend.Models;

/// <summary>Lengths count UTF-16 code units, including spaces and punctuation. Preferred bounds are guidance.</summary>
public record BatchLengthConstraints(int Minimum = 40, int Maximum = 80, int PreferredMinimum = 55, int PreferredMaximum = 60);
/// <summary>
/// Coverage requires one ordinal occurrence of every listed target. Token stages use single ASCII spaces,
/// without leading/trailing spaces. Isolated tokens contain one unit; combinations contain two;
/// word tokens contain letters, digits or combining marks. Practical text permits the full supplied policy.
/// Empty coverage lists impose no invented targets. Natural-language quality is outside this contract.
/// </summary>
public record BatchExerciseSpecification(int Order, AdaptationExerciseType Type,
    IReadOnlyList<string> RequiredCharacters, IReadOnlyList<string> RequiredBigrams);

/// <summary>Frozen backend-owned request. Construct through BatchGenerationRequestMapper.</summary>
public sealed class BatchGenerationRequest
{
    public const string SupportedContractVersion = "1";
    public string ContractVersion => SupportedContractVersion;
    public int LayoutId { get; }
    public string Language { get; }
    public IReadOnlyList<string> TargetCharacters { get; }
    public IReadOnlyList<string> TargetBigrams { get; }
    /// <summary>Explicit alphabet including permitted punctuation and ASCII space. Other whitespace is forbidden.</summary>
    public IReadOnlyList<string> AllowedCharacters { get; }
    public BatchLengthConstraints Length { get; }
    public IReadOnlyList<BatchExerciseSpecification> Exercises { get; }

    internal BatchGenerationRequest(int layoutId, string language, IReadOnlyList<string> characters,
        IReadOnlyList<string> bigrams, IReadOnlyList<string> allowed, BatchLengthConstraints length,
        IReadOnlyList<BatchExerciseSpecification> exercises)
    {
        LayoutId = layoutId;
        Language = language;
        TargetCharacters = characters;
        TargetBigrams = bigrams;
        AllowedCharacters = allowed;
        Length = length;
        Exercises = exercises;
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record GeneratedBatchExercise(int Order, AdaptationExerciseType Type, string Text);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record BatchGenerationResponse(string ContractVersion, IReadOnlyList<GeneratedBatchExercise> Exercises);
/// <summary>Null order denotes a batch-level error. Codes are stable machine-readable identifiers.</summary>
public record BatchValidationError(int? ExerciseOrder, string Code, string Message);
public record BatchValidationResult(IReadOnlyList<BatchValidationError> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
