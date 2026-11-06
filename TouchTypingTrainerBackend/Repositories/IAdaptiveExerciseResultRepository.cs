namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped AdaptiveExerciseResult database operations.
    /// </summary>
    public interface IAdaptiveExerciseResultRepository
    {
        /// <summary>
        /// Calls dbo.SelectAdaptiveExerciseResults for the supplied user.
        /// </summary>
        Task<List<AdaptiveExerciseResult>> GetAdaptiveExerciseResultsAsync(string userId, int? adaptiveExerciseId = null);

        /// <summary>
        /// Calls dbo.InsertAdaptiveExerciseResult for the supplied user.
        /// </summary>
        Task<int> InsertAdaptiveExerciseResultAsync(string userId, AdaptiveExerciseResult result);
    }
}
