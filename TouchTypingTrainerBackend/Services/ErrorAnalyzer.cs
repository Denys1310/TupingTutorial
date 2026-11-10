using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public class ErrorAnalyzer : IErrorAnalyzer
{
    public ErrorAnalysisResult Analyze(RegularTypingTelemetryBatch telemetry)
    {
        ArgumentNullException.ThrowIfNull(telemetry);
        var duplicateIds = telemetry.Sessions.Where(s => s?.Session is not null)
            .GroupBy(s => s.Session.Id).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return new ErrorAnalysisResult(telemetry.Sessions.Select(s => AnalyzeSession(s, duplicateIds)).ToArray());
    }

    private static SessionErrorAnalysis AnalyzeSession(RegularTypingSessionTelemetry? input, HashSet<int> duplicateIds)
    {
        var session = input?.Session;
        var issues = new List<TelemetryAnalysisIssue>();
        SessionErrorAnalysis Rejected() => new(session?.Id, session?.LayoutId, input?.ResultType ?? 0,
            issues.ToArray(), Array.Empty<CharacterErrorStatistics>(),
            Array.Empty<CharacterConfusionStatistics>(), Array.Empty<BigramErrorStatistics>());

        if (input is null || session is null)
        {
            issues.Add(new("MissingSession"));
            return Rejected();
        }
        if (input.ResultType is not (0 or 1) || session.UserResultId is null or <= 0
            || session.AdaptiveExerciseResultId.HasValue)
            issues.Add(new("UnsupportedSource"));
        if (session.Id <= 0 || session.LayoutId <= 0) issues.Add(new("InvalidSessionIdentity"));
        if (duplicateIds.Contains(session.Id)) issues.Add(new("DuplicateSession"));
        var text = session.TextSnapshot;
        if (text is null) issues.Add(new("MissingText"));
        else if (text.Any(char.IsSurrogate)) issues.Add(new("UnsupportedUnicode"));
        if (issues.Count > 0) return Rejected();

        var currentPosition = 0;
        var previousSequence = -1;
        var sequences = new HashSet<int>();
        foreach (var e in input.Events)
        {
            if (e is null)
            {
                issues.Add(new("MissingEvent"));
                continue;
            }
            var issueCount = issues.Count;
            void Issue(string code) => issues.Add(new(code, e.SequenceNumber));
            if (e.SequenceNumber < 0) Issue("InvalidSequence");
            if (!sequences.Add(e.SequenceNumber)) Issue("DuplicateSequence");
            if (e.SequenceNumber <= previousSequence) Issue("SequenceOutOfOrder");
            previousSequence = e.SequenceNumber;
            if (e.TypingSessionContextId != session.Id) Issue("EventSessionMismatch");
            if (e.EventType != 0) Issue("UnsupportedEventType");
            if (!IsCharacter(e.ExpectedCharacter) || !IsCharacter(e.ActualCharacter)) Issue("InvalidCharacter");
            if (e.Position < 0 || e.Position >= text!.Length) Issue("PositionOutOfBounds");
            else if (IsCharacter(e.ExpectedCharacter) && e.ExpectedCharacter![0] != text[e.Position])
                Issue("ExpectedCharacterMismatch");
            if (e.Position != currentPosition) Issue("InvalidPositionProgression");
            if (issues.Count == issueCount && e.ExpectedCharacter == e.ActualCharacter) currentPosition++;
        }
        if (currentPosition != text!.Length) issues.Add(new("MissingCompletedPositions"));
        if (issues.Count > 0) return Rejected();

        var incorrect = input.Events.Where(e => e.ExpectedCharacter != e.ActualCharacter).ToArray();
        var errorPositions = incorrect.Select(e => e.Position).ToHashSet();
        var characters = input.Events.GroupBy(e => e.ExpectedCharacter!, StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new CharacterErrorStatistics(g.Key, g.Count(), g.Count(e => e.ExpectedCharacter != e.ActualCharacter)))
            .ToArray();
        var confusions = incorrect.GroupBy(e => (Expected: e.ExpectedCharacter!, Actual: e.ActualCharacter!))
            .OrderBy(g => g.Key.Expected, StringComparer.Ordinal).ThenBy(g => g.Key.Actual, StringComparer.Ordinal)
            .Select(g => new CharacterConfusionStatistics(g.Key.Expected, g.Key.Actual, g.Count())).ToArray();
        var bigrams = Enumerable.Range(0, Math.Max(0, text.Length - 1))
            .GroupBy(position => text.Substring(position, 2), StringComparer.Ordinal)
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new BigramErrorStatistics(g.Key, g.Count(),
                g.Count(position => errorPositions.Contains(position) || errorPositions.Contains(position + 1))))
            .ToArray();
        return new(session.Id, session.LayoutId, input.ResultType, Array.Empty<TelemetryAnalysisIssue>(),
            characters, confusions, bigrams);
    }

    private static bool IsCharacter(string? value) => value is { Length: 1 } && !char.IsSurrogate(value[0]);
}
