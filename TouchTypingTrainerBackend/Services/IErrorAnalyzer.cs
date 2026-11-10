using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IErrorAnalyzer
{
    /// <summary>Analyzes retrieved sessions without I/O or mutation. Positions are .NET UTF-16
    /// indices. V1 accepts one non-surrogate UTF-16 code unit per input; no normalization.
    /// Invalid sessions are rejected in full with diagnostics. Sequence gaps are allowed,
    /// but sequence order must be strictly increasing. Timing is not analyzed.</summary>
    ErrorAnalysisResult Analyze(RegularTypingTelemetryBatch telemetry);
}
