using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public class RegularSkillProfileRebuilder(ITypingTelemetryRepository telemetry, ISkillStatisticsRepository statistics,
    IErrorAnalyzer analyzer, ISkillProfileBuilder builder) : IRegularSkillProfileRebuilder
{
    private const int BatchSize = 100;

    private sealed record SessionContent(int Id, int? UserResultId, int? AdaptiveExerciseResultId, int LayoutId,
        DateTime StartedAt, DateTime CompletedAt, long DurationMs, string TextSnapshot, byte ResultType);
    private sealed record EventContent(long Id, int TypingSessionContextId, int SequenceNumber, int Position,
        string? ExpectedCharacter, string? ActualCharacter, byte EventType, long ElapsedMs, string? KeyCode);
    private sealed record ObservedSession(SessionContent Session, EventContent[] Events);

    public async Task<RegularSkillProfileRebuildResult> RebuildAsync(string userId, int layoutId, string algorithmVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (userId.Length > 450) throw new ArgumentException("Maximum 450 UTF-16 units.", nameof(userId));
        if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
        ArgumentException.ThrowIfNullOrWhiteSpace(algorithmVersion);
        if (algorithmVersion.Length > 30) throw new ArgumentException("Maximum 30 UTF-16 units.", nameof(algorithmVersion));
        cancellationToken.ThrowIfCancellationRequested();

        // Repository ordering is CreatedAt DESC, Id DESC, exactly as used by replacement SQL.
        var snapshots = await statistics.GetSkillProfileSnapshotsAsync(userId, layoutId);
        cancellationToken.ThrowIfCancellationRequested();
        var snapshot = snapshots.FirstOrDefault();
        var expectedSnapshotId = snapshot?.Id ?? 0;
        AggregatedSkillProfile? baseline = null;
        if (snapshot is not null)
        {
            Require(snapshot.Id > 0 && snapshot.LayoutId == layoutId, "Invalid snapshot identity.");
            Require(string.Equals(snapshot.AlgorithmVersion, algorithmVersion, StringComparison.Ordinal),
                "Baseline algorithm semantics are not compatible.");
            baseline = RegularSkillProfileBaseline.Read(snapshot.ProfileData, layoutId);
        }

        var analyses = new List<ErrorAnalysisResult>();
        var first = await ScanAsync(userId, layoutId, analyses, cancellationToken);
        var second = await ScanAsync(userId, layoutId, null, cancellationToken);
        // Immutable copies include every persisted session/event field, in received event order.
        // Two equal scans reduce late-upload risk but cannot provide a transactional snapshot.
        Require(first.Count == second.Count && first.Zip(second).All(p => p.First.Session == p.Second.Session
            && p.First.Events.SequenceEqual(p.Second.Events)), "Telemetry changed between full scans.");
        cancellationToken.ThrowIfCancellationRequested();
        if (first.Count == 0)
            return new(RegularSkillProfileRebuildStatus.NoTelemetry);

        var profile = builder.Build(analyses);
        if (baseline is not null) RegularSkillProfileBaseline.EnsureNoRegression(baseline, profile);
        cancellationToken.ThrowIfCancellationRequested();
        // Do not catch/retry: SQL may have committed before a cancelled/lost result is observed.
        var persisted = await statistics.ReplaceRegularSkillProfileAsync(userId, layoutId, profile,
            algorithmVersion, expectedSnapshotId, cancellationToken);
        return new(RegularSkillProfileRebuildStatus.Persisted, persisted.SnapshotId, persisted.PersistedAt);
    }

    public async Task<AggregatedSkillProfile> BuildAfterAsync(string userId, int layoutId, DateTime cutoff,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (userId.Length > 450) throw new ArgumentException("Maximum 450 UTF-16 units.", nameof(userId));
        if (layoutId <= 0) throw new ArgumentOutOfRangeException(nameof(layoutId));
        var analyses = new List<ErrorAnalysisResult>();
        var first = await ScanAsync(userId, layoutId, analyses, cancellationToken, cutoff);
        var second = await ScanAsync(userId, layoutId, null, cancellationToken, cutoff);
        Require(first.Count == second.Count && first.Zip(second).All(p => p.First.Session == p.Second.Session
            && p.First.Events.SequenceEqual(p.Second.Events)), "Telemetry changed between full scans.");
        cancellationToken.ThrowIfCancellationRequested();
        return builder.Build(analyses);
    }

    private async Task<List<ObservedSession>> ScanAsync(string userId, int layoutId, List<ErrorAnalysisResult>? analyses,
        CancellationToken cancellationToken, DateTime? cutoff = null)
    {
        var content = new List<ObservedSession>();
        var eventIds = new HashSet<long>();
        var cursor = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await telemetry.GetRegularTypingTelemetryBatchAsync(userId, layoutId, cursor, BatchSize, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Require(page is not null, "Missing telemetry page.");
            Require(page!.ReturnedSessionCount <= BatchSize
                && page.MayHaveMore == (page.ReturnedSessionCount == BatchSize), "Invalid pagination metadata.");
            var previous = cursor;
            foreach (var input in page.Sessions)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Require(input?.Session is not null, "Missing session.");
                var session = input!.Session;
                Require(session.Id > previous, "Session IDs must be unique and strictly increasing.");
                Require(session.LayoutId == layoutId && session.UserResultId is > 0
                    && session.AdaptiveExerciseResultId is null && input.ResultType is 0 or 1, "Unexpected session scope or source.");
                Require(session.TextSnapshot is not null && session.DurationMs >= 0 && session.CompletedAt >= session.StartedAt
                    && input.Events.Count > 0, "Malformed session metadata or missing events.");
                var sequence = -1;
                foreach (var e in input.Events)
                {
                    Require(e is not null && e.Id > 0 && eventIds.Add(e.Id) && e.TypingSessionContextId == session.Id
                        && e.SequenceNumber > sequence && e.ElapsedMs >= 0, "Malformed event or event ordering.");
                    sequence = e!.SequenceNumber;
                }
                // Copy immediately, so later mutations of repository objects cannot alter scan one.
                content.Add(new(new(session.Id, session.UserResultId, session.AdaptiveExerciseResultId, session.LayoutId,
                    session.StartedAt, session.CompletedAt, session.DurationMs, session.TextSnapshot!, input.ResultType),
                    input.Events.Select(e => new EventContent(e.Id, e.TypingSessionContextId, e.SequenceNumber,
                        e.Position, e.ExpectedCharacter, e.ActualCharacter, e.EventType, e.ElapsedMs, e.KeyCode)).ToArray()));
                previous = session.Id;
            }
            Require(page.NextAfterSessionId == previous, "Cursor does not match the last returned session.");
            // Preserve full-history pagination and consistency checks, but analyze only
            // eligible whole sessions. A session may start before the cutoff.
            var eligible = new RegularTypingTelemetryBatch();
            eligible.Sessions.AddRange(page.Sessions.Where(s => !cutoff.HasValue || s.Session.CompletedAt > cutoff.Value));
            if (analyses is not null && eligible.ReturnedSessionCount > 0)
            {
                var analysis = analyzer.Analyze(eligible);
                Require(analysis?.Sessions is not null && analysis.Sessions.Count == eligible.ReturnedSessionCount,
                    "Analyzer/session identity mismatch.");
                var expected = eligible.Sessions.ToDictionary(s => s.Session.Id);
                var seen = new HashSet<int>();
                foreach (var result in analysis!.Sessions)
                {
                    Require(result is not null && result.SessionId.HasValue && seen.Add(result.SessionId.Value)
                        && expected.ContainsKey(result.SessionId.Value), "Analyzer/session identity mismatch.");
                    var input = expected[result!.SessionId!.Value];
                    Require(result.LayoutId == input.Session.LayoutId && result.ResultType == input.ResultType,
                        "Analyzer/session scope mismatch.");
                    Require(result.Issues is not null && result.Issues.Count == 0,
                        $"Invalid telemetry in session {result.SessionId}: {string.Join(", ", result.Issues?.Select(i => i.Code) ?? [])}.");
                }
                analyses.Add(analysis);
            }
            if (!page.MayHaveMore) return content;
            cursor = page.NextAfterSessionId;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
