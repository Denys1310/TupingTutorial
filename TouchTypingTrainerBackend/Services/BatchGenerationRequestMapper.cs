using System.Globalization;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public static class BatchGenerationRequestMapper
{
    public static BatchGenerationRequest Map(AdaptationPlan plan, IReadOnlyCollection<string> allowedCharacters,
        BatchLengthConstraints? length = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(allowedCharacters);
        length ??= new();
        Require(plan.LayoutId > 0 && !string.IsNullOrWhiteSpace(plan.Language)
            && plan.StrategyVersion == "1", "A v1 adaptation plan with layout and language is required.");
        Require(length.Minimum > 0 && length.Minimum <= length.PreferredMinimum
            && length.PreferredMinimum <= length.PreferredMaximum && length.PreferredMaximum <= length.Maximum,
            "Length bounds must be positive and ordered.");
        Require(allowedCharacters.Count > 0 && allowedCharacters.All(c => Key(c, 1)
            && !char.IsControl(c[0]) && (!char.IsWhiteSpace(c[0]) || c == " ")),
            "Policy characters must be nonsurrogate, noncontrol UTF-16 units; only ASCII space is permitted whitespace.");
        var allowed = allowedCharacters.OrderBy(c => c, StringComparer.Ordinal).ToArray();
        Require(allowed.Distinct(StringComparer.Ordinal).Count() == allowed.Length && allowed.Contains(" ")
            && allowed.Any(c => IsWordCharacter(c[0])), "Policy must be unique and include space and word characters.");
        string[] Targets(IReadOnlyList<AdaptationTarget> targets, int width, int maximum)
        {
            Require(targets is not null && targets.Count <= maximum, "Invalid target collection.");
            Require(targets!.All(t => t is not null && Key(t.Key, width)
                && t.Key.All(c => allowed.Contains(c.ToString(), StringComparer.Ordinal))),
                "Targets must be supported by the generation policy.");
            var keys = targets!.Select(t => t.Key).OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Require(keys.Distinct(StringComparer.Ordinal).Count() == keys.Length, "Duplicate targets.");
            return keys;
        }
        var characters = Targets(plan.Characters, 1, 3);
        var bigrams = Targets(plan.Bigrams, 2, 2);
        Require(plan.Exercises is not null && plan.Exercises.Count == 4, "Exactly four plan stages are required.");
        var stages = plan.Exercises!.OrderBy(e => e?.Order).ToArray();
        for (var i = 0; i < 4; i++)
            Require(stages[i] is not null && stages[i].Order == i + 1 && stages[i].Type == (AdaptationExerciseType)i,
                "Invalid plan stage order or type.");
        var specifications = stages.Select(s =>
        {
            bool Applicable(string target) => s.Type switch
            {
                AdaptationExerciseType.IsolatedCharacters or AdaptationExerciseType.Combinations => !target.Contains(' '),
                AdaptationExerciseType.Words => target.All(IsWordCharacter),
                _ => true
            };
            var requiredCharacters = s.Type == AdaptationExerciseType.Combinations ? [] : characters.Where(Applicable).ToArray();
            var requiredBigrams = s.Type == AdaptationExerciseType.IsolatedCharacters ? [] : bigrams.Where(Applicable).ToArray();
            return new BatchExerciseSpecification(s.Order, s.Type,
                Array.AsReadOnly(requiredCharacters), Array.AsReadOnly(requiredBigrams));
        }).ToArray();
        return new(plan.LayoutId, plan.Language, Array.AsReadOnly(characters), Array.AsReadOnly(bigrams),
            Array.AsReadOnly(allowed), length with { }, Array.AsReadOnly(specifications));
    }

    internal static bool IsWordCharacter(char c) => char.IsLetterOrDigit(c)
        || char.GetUnicodeCategory(c) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
    private static bool Key(string? key, int width) => key?.Length == width && !key.Any(char.IsSurrogate);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ArgumentException(message);
    }
}
