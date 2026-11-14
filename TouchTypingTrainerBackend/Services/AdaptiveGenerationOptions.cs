namespace TouchTypingTrainerBackend.Services;

/// <summary>Server-owned policy; no policy is enabled by default.</summary>
public sealed class AdaptiveGenerationOptions
{
    public const string SectionName = "AdaptiveGeneration";
    public Dictionary<int, AdaptiveLayoutPolicy> Layouts { get; set; } = new();
}

public sealed class AdaptiveLayoutPolicy
{
    public string Language { get; set; } = "";
    /// <summary>Explicit allowlist, including ASCII space and each permitted punctuation character.
    /// Every nonspace entry must occur in the selected layout's normal or shift keys.</summary>
    public string AllowedCharacters { get; set; } = "";
}
