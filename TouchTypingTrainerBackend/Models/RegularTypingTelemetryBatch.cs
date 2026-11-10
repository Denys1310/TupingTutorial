namespace TouchTypingTrainerBackend.Models;

/// <summary>Internal regular-result telemetry, with all attempts retained.</summary>
public class RegularTypingSessionTelemetry
{
    public TypingSessionContext Session { get; init; } = null!;
    /// <summary>UserResult.ResultType: 0 exercise, 1 test; not skill SourceType.</summary>
    public byte ResultType { get; init; }
    public List<TypingEvent> Events { get; } = new();
}

public class RegularTypingTelemetryBatch
{
    public List<RegularTypingSessionTelemetry> Sessions { get; } = new();
    public int ReturnedSessionCount => Sessions.Count;
    public int NextAfterSessionId { get; init; }
    /// <summary>A full page may have a successor; this is not an exact existence check.</summary>
    public bool MayHaveMore { get; init; }
}
