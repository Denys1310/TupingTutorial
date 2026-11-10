using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface ISkillProfileBuilder
{
    /// <summary>Aggregates one user's retrieved analyses for one layout without I/O or mutation.
    /// Rejects invalid analyses, duplicate session IDs and malformed statistics with ArgumentException.
    /// Counter overflow throws OverflowException. No partial profile is returned.</summary>
    AggregatedSkillProfile Build(IEnumerable<ErrorAnalysisResult> analyses);
}
