using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

/// <summary>Validates the existing aggregate counter and completed-session invariants.</summary>
internal static class AdaptationProfileValidator
{
    internal static void Validate(AggregatedSkillProfile profile, int layoutId)
    {
        static bool Key(string? value, int length) => value?.Length == length && !value.Any(char.IsSurrogate);
        Require(profile.Sources is not null && profile.ContributingSessionCount >= 0);
        Require(profile.ContributingSessionCount == 0
            ? profile.LayoutId is null && profile.Sources!.Count == 0 : profile.LayoutId == layoutId);
        var sources = new HashSet<byte>();
        long sessions = 0;
        foreach (var s in profile.Sources!)
        {
            Require(s is not null && s.ResultType is 0 or 1 && sources.Add(s.ResultType) && s.ContributingSessionCount > 0);
            Require(s!.Characters is not null && s.Combinations is not null && s.Confusions is not null);
            sessions += s.ContributingSessionCount;
            var characters = new Dictionary<string, AggregatedCharacterSkill>(StringComparer.Ordinal);
            foreach (var c in s.Characters!)
            {
                Require(c is not null && Key(c.Character, 1));
                Require(c!.TotalAttempts > 0 && c.ErrorCount >= 0 && c.ErrorCount < c.TotalAttempts
                    && c.ContributingSessionCount > 0 && c.ContributingSessionCount <= s.ContributingSessionCount
                    && c.ContributingSessionCount <= c.TotalAttempts - c.ErrorCount && characters.TryAdd(c.Character, c));
            }
            var pairs = new HashSet<(string, string)>();
            var errors = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (var c in s.Confusions!)
            {
                Require(c is not null && Key(c.ExpectedCharacter, 1) && Key(c.ActualCharacter, 1));
                Require(c!.ExpectedCharacter != c.ActualCharacter && c.Count > 0 && c.ContributingSessionCount > 0
                    && c.ContributingSessionCount <= c.Count && characters.ContainsKey(c.ExpectedCharacter)
                    && pairs.Add((c.ExpectedCharacter, c.ActualCharacter)));
                Require(c.ContributingSessionCount <= characters[c.ExpectedCharacter].ContributingSessionCount);
                errors[c.ExpectedCharacter] = errors.GetValueOrDefault(c.ExpectedCharacter) + c.Count;
            }
            foreach (var c in characters.Values) Require(errors.GetValueOrDefault(c.Character) == c.ErrorCount);
            var bigrams = new HashSet<string>(StringComparer.Ordinal);
            long occurrences = 0;
            foreach (var b in s.Combinations!)
            {
                Require(b is not null && Key(b.Bigram, 2));
                Require(b!.TotalOccurrences > 0 && b.ErrorOccurrences >= 0 && b.ErrorOccurrences <= b.TotalOccurrences
                    && b.ContributingSessionCount > 0 && b.ContributingSessionCount <= s.ContributingSessionCount
                    && b.ContributingSessionCount <= b.TotalOccurrences && bigrams.Add(b.Bigram));
                Require(b.Bigram.All(c => characters.ContainsKey(c.ToString())));
                var first = characters[b.Bigram[0].ToString()];
                var second = characters[b.Bigram[1].ToString()];
                Require(b.ContributingSessionCount <= Math.Min(first.ContributingSessionCount, second.ContributingSessionCount)
                    && b.TotalOccurrences <= first.TotalAttempts - first.ErrorCount
                    && b.TotalOccurrences <= second.TotalAttempts - second.ErrorCount
                    && b.ErrorOccurrences <= (long)first.ErrorCount + second.ErrorCount);
                Require(first.Character != second.Character
                    || b.TotalOccurrences <= first.TotalAttempts - first.ErrorCount - first.ContributingSessionCount);
                occurrences += b.TotalOccurrences;
            }
            var positions = characters.Values.Sum(c => (long)c.TotalAttempts - c.ErrorCount);
            var minimum = characters.Count == 0 ? 0 : characters.Values.Max(c => c.ContributingSessionCount);
            Require(positions - occurrences >= minimum && positions - occurrences <= s.ContributingSessionCount);
        }
        Require(sessions == profile.ContributingSessionCount);
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new ArgumentException("Malformed or inconsistent adaptation profile.", "profile");
    }
}

