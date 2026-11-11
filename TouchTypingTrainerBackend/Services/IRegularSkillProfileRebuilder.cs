using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IRegularSkillProfileRebuilder
{
    /// <summary>Rebuilds observed regular history using two matching full scans. This is not a transactional
    /// database snapshot. No retries are performed. Failure or cancellation during persistence can occur
    /// after commit; reconcile the latest snapshot before retrying.</summary>
    Task<RegularSkillProfileRebuildResult> RebuildAsync(string userId, int layoutId, string algorithmVersion,
        CancellationToken cancellationToken = default);
}
