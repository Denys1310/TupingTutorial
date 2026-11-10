using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public class SkillProfileBuilder : ISkillProfileBuilder
{
    public AggregatedSkillProfile Build(IEnumerable<ErrorAnalysisResult> analyses)
    {
        ArgumentNullException.ThrowIfNull(analyses);
        var sessions = new List<SessionErrorAnalysis>();
        var ids = new HashSet<int>();
        int? layoutId = null;
        foreach (var analysis in analyses)
        {
            Require(analysis?.Sessions is not null, "Analysis and session collection are required.");
            foreach (var session in analysis!.Sessions)
            {
                Validate(session);
                Require(ids.Add(session.SessionId!.Value), "Duplicate SessionId.");
                Require(layoutId is null || layoutId == session.LayoutId, "Mixed LayoutId values.");
                layoutId = session.LayoutId;
                sessions.Add(session);
            }
        }

        var sources = sessions.GroupBy(s => s.ResultType).OrderBy(g => g.Key).Select(source =>
        {
            var characters = source.SelectMany(s => s.Characters).GroupBy(c => c.Character, StringComparer.Ordinal)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new AggregatedCharacterSkill(g.Key, Sum(g.Select(c => c.TotalAttempts)),
                    Sum(g.Select(c => c.ErrorCount)), Sum(g.Select(_ => 1)))).ToArray();
            var combinations = source.SelectMany(s => s.Bigrams).GroupBy(b => b.Bigram, StringComparer.Ordinal)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new AggregatedCombinationSkill(g.Key, Sum(g.Select(b => b.TotalOccurrences)),
                    Sum(g.Select(b => b.ErrorOccurrences)), Sum(g.Select(_ => 1)))).ToArray();
            var confusions = source.SelectMany(s => s.Confusions).GroupBy(c => (c.ExpectedCharacter, c.ActualCharacter))
                .OrderBy(g => g.Key.ExpectedCharacter, StringComparer.Ordinal)
                .ThenBy(g => g.Key.ActualCharacter, StringComparer.Ordinal)
                .Select(g => new AggregatedCharacterConfusion(g.Key.ExpectedCharacter, g.Key.ActualCharacter,
                    Sum(g.Select(c => c.Count)), Sum(g.Select(_ => 1)))).ToArray();
            return new SourceSkillProfile(source.Key, Sum(source.Select(_ => 1)), characters, combinations, confusions);
        }).ToArray();
        return new(layoutId, Sum(sessions.Select(_ => 1)), sources);
    }

    private static void Validate(SessionErrorAnalysis? session)
    {
        Require(session is not null, "Session analysis is required.");
        Require(session!.Issues is not null && session.Issues.Count == 0, "Invalid session analysis.");
        Require(session.SessionId is > 0 && session.LayoutId is > 0, "Positive session and layout IDs are required.");
        Require(session.ResultType is 0 or 1, "Only regular exercise and test sources are supported.");
        Require(session.Characters is not null && session.Bigrams is not null && session.Confusions is not null,
            "Statistic collections are required.");
        var characters = new Dictionary<string, CharacterErrorStatistics>(StringComparer.Ordinal);
        foreach (var character in session.Characters!)
        {
            Require(character is not null && IsCharacter(character.Character), "Invalid character key.");
            Require(character!.TotalAttempts > 0 && character.ErrorCount >= 0
                && character.ErrorCount < character.TotalAttempts, "Invalid character counters.");
            Require(characters.TryAdd(character.Character, character), "Duplicate character key within session.");
        }
        var bigrams = new HashSet<string>(StringComparer.Ordinal);
        foreach (var bigram in session.Bigrams!)
        {
            Require(bigram is not null && bigram.Bigram is { Length: 2 } && !bigram.Bigram.Any(char.IsSurrogate),
                "Invalid bigram key.");
            Require(bigram!.TotalOccurrences > 0 && bigram.ErrorOccurrences >= 0
                && bigram.ErrorOccurrences <= bigram.TotalOccurrences, "Invalid bigram counters.");
            Require(bigrams.Add(bigram.Bigram), "Duplicate bigram key within session.");
            Require(bigram.Bigram.All(c => characters.ContainsKey(c.ToString())), "Bigram references absent character.");
        }
        var pairs = new HashSet<(string, string)>();
        var confusionErrors = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var confusion in session.Confusions!)
        {
            Require(confusion is not null && IsCharacter(confusion.ExpectedCharacter) && IsCharacter(confusion.ActualCharacter)
                && confusion.ExpectedCharacter != confusion.ActualCharacter && confusion.Count > 0, "Invalid confusion.");
            Require(pairs.Add((confusion!.ExpectedCharacter, confusion.ActualCharacter)), "Duplicate confusion key within session.");
            Require(characters.ContainsKey(confusion.ExpectedCharacter), "Confusion references absent character.");
            confusionErrors.TryGetValue(confusion.ExpectedCharacter, out var count);
            confusionErrors[confusion.ExpectedCharacter] = checked(count + confusion.Count);
        }
        foreach (var character in characters.Values)
        {
            confusionErrors.TryGetValue(character.Character, out var count);
            Require(count == character.ErrorCount, "Confusion counts must match character errors.");
        }
        // Each completed target position has exactly one correct attempt. A complete
        // target of length N has max(0, N - 1) overlapping bigram occurrences.
        var positions = Sum(characters.Values.Select(c => c.TotalAttempts - c.ErrorCount));
        Require(Sum(session.Bigrams!.Select(b => b.TotalOccurrences)) == Math.Max(0, positions - 1),
            "Bigram occurrences must match the completed target position count.");
    }

    private static bool IsCharacter(string? value) => value is { Length: 1 } && !char.IsSurrogate(value[0]);

    private static int Sum(IEnumerable<int> values)
    {
        var sum = 0;
        foreach (var value in values) sum = checked(sum + value);
        return sum;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ArgumentException(message, "analyses");
    }
}
