using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped SkillStatistics database operations.
    /// </summary>
    public interface ISkillStatisticsRepository
    {
        /// <summary>Replaces all regular sources and stores a complete snapshot using optimistic concurrency.</summary>
        Task<RegularSkillProfilePersistenceResult> ReplaceRegularSkillProfileAsync(string userId, int layoutId,
            AggregatedSkillProfile profile, string algorithmVersion, int expectedSnapshotId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Calls dbo.SelectUserCharacterSkills for the supplied user.
        /// </summary>
        Task<List<UserCharacterSkill>> GetUserCharacterSkillsAsync(string userId, int? layoutId = null, byte? sourceType = null);

        /// <summary>
        /// Calls dbo.SelectUserCombinationSkills for the supplied user.
        /// </summary>
        Task<List<UserCombinationSkill>> GetUserCombinationSkillsAsync(string userId, int? layoutId = null, byte? sourceType = null);

        /// <summary>
        /// Calls dbo.SelectUserCharacterConfusions for the supplied user.
        /// </summary>
        Task<List<UserCharacterConfusion>> GetUserCharacterConfusionsAsync(string userId, int? layoutId = null, byte? sourceType = null);

        /// <summary>
        /// Calls dbo.SelectSkillProfileSnapshots for the supplied user.
        /// </summary>
        Task<List<SkillProfileSnapshot>> GetSkillProfileSnapshotsAsync(string userId, int? layoutId = null);
    }
}
