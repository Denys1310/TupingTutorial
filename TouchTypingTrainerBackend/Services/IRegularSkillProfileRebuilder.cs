using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IRegularSkillProfileRebuilder
{
    /// <summary>Builds a temporary profile from sessions completed strictly after cutoff,
    /// without reading snapshots or replacing historical statistics.</summary>
    Task<AggregatedSkillProfile> BuildAfterAsync(string userId, int layoutId, DateTime cutoff,
        CancellationToken cancellationToken = default);

    /// <summary>Rebuilds observed regular history using two matching full scans. This is not a transactional
    /// database snapshot. No retries are performed. Failure or cancellation during persistence can occur
    /// after commit; reconcile the latest snapshot before retrying.</summary>
    Task<RegularSkillProfileRebuildResult> RebuildAsync(string userId, int layoutId, string algorithmVersion,
        CancellationToken cancellationToken = default);
}
