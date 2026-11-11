using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public class AdaptationEngine : IAdaptationEngine
{
    public AdaptationDecision CreatePlan(AdaptationInput input, AdaptationOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Profile);
        ArgumentNullException.ThrowIfNull(options);
        Require(input.LayoutId > 0 && !string.IsNullOrWhiteSpace(input.Language), "Layout and language are required.");
        Require(double.IsFinite(options.RegularWeight) && options.RegularWeight > 0
            && double.IsFinite(options.TestingWeight) && options.TestingWeight > 0,
            "Source weights must be finite and positive.");
        Require(options.MinimumObservations > 0 && options.MaximumCharacters is > 0 and <= 3
            && options.MaximumBigrams is > 0 and <= 2, "Invalid observation threshold or target limits.");
        Require(input.SupportedCharacters is not null && input.SupportedCharacters.Count > 0,
            "A nonempty supported-character policy is required.");
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in input.SupportedCharacters!)
            Require(Key(key, 1) && allowed.Add(key), "Invalid or duplicate policy character.");
        AdaptationProfileValidator.Validate(input.Profile, input.LayoutId);

        var characters = new List<(string Key, AdaptationSourceEvidence Evidence)>();
        var bigrams = new List<(string Key, AdaptationSourceEvidence Evidence)>();
        foreach (var source in input.Profile.Sources.OrderBy(s => s.ResultType))
        {
            var weight = source.ResultType == 0 ? options.RegularWeight : options.TestingWeight;
            foreach (var c in source.Characters.Where(c => allowed.Contains(c.Character)))
                characters.Add((c.Character, new(source.ResultType, c.TotalAttempts, c.ErrorCount, c.ContributingSessionCount, weight)));
            foreach (var b in source.Combinations.Where(b => b.Bigram.All(c => allowed.Contains(c.ToString()))))
                bigrams.Add((b.Bigram, new(source.ResultType, b.TotalOccurrences, b.ErrorOccurrences, b.ContributingSessionCount, weight)));
        }

        // Normalize weights to avoid overflow for valid, very large finite configuration values.
        // Sources are always accumulated in ResultType order, independent of input ordering.
        AdaptationTarget[] Priorities(List<(string Key, AdaptationSourceEvidence Evidence)> entries) => entries
            .GroupBy(e => e.Key, StringComparer.Ordinal).Select(g =>
            {
                var evidence = g.Select(e => e.Evidence).OrderBy(e => e.ResultType).ToArray();
                var scale = evidence.Max(e => e.Weight);
                var score = evidence.Sum(e => (e.Weight / scale) * ((double)e.Errors / e.Observations))
                    / evidence.Sum(e => e.Weight / scale);
                return new AdaptationTarget(g.Key, score, evidence.Sum(e => (long)e.Observations),
                    evidence.Sum(e => (long)e.Errors), Array.AsReadOnly(evidence));
            }).Where(t => t.Observations >= options.MinimumObservations)
            .OrderByDescending(t => t.Score).ThenBy(t => t.Key, StringComparer.Ordinal).ToArray();

        var characterPriorities = Priorities(characters);
        var bigramPriorities = Priorities(bigrams);
        if (characterPriorities.Length == 0 && bigramPriorities.Length == 0)
            return new(AdaptationStatus.InsufficientObservations, null);
        var selectedCharacters = characterPriorities.Where(t => t.Errors > 0).Take(options.MaximumCharacters).ToArray();
        var selectedBigrams = bigramPriorities.Where(t => t.Errors > 0).Take(options.MaximumBigrams).ToArray();
        if (selectedCharacters.Length == 0 && selectedBigrams.Length == 0)
            return new(AdaptationStatus.NoProblematicTargets, null);
        var exercises = new[]
        {
            new AdaptationExerciseSpecification(1, AdaptationExerciseType.IsolatedCharacters),
            new AdaptationExerciseSpecification(2, AdaptationExerciseType.Combinations),
            new AdaptationExerciseSpecification(3, AdaptationExerciseType.Words),
            new AdaptationExerciseSpecification(4, AdaptationExerciseType.PracticalText)
        };
        return new(AdaptationStatus.PlanCreated, new(input.LayoutId, input.Language, "1",
            Array.AsReadOnly(selectedCharacters), Array.AsReadOnly(selectedBigrams), Array.AsReadOnly(exercises)));
    }

    private static bool Key(string? value, int length) => value?.Length == length && !value.Any(char.IsSurrogate);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ArgumentException(message);
    }
}
