namespace TouchTypingTrainerBackend.Repositories
{
    /// <summary>
    /// User-scoped AdaptiveExercise database operations.
    /// </summary>
    public interface IAdaptiveExerciseRepository
    {
        /// <summary>
        /// Calls dbo.SelectAdaptiveExercises for the supplied user.
        /// </summary>
        Task<List<AdaptiveExercise>> GetAdaptiveExercisesAsync(string userId, int? layoutId = null);

        /// <summary>
        /// Calls dbo.SelectAdaptiveExerciseById for the supplied user.
        /// </summary>
        Task<AdaptiveExercise?> GetAdaptiveExerciseByIdAsync(string userId, int id);

        /// <summary>
        /// Calls dbo.InsertAdaptiveExercise for the supplied user.
        /// </summary>
        Task<int> InsertAdaptiveExerciseAsync(string userId, AdaptiveExercise exercise);
    }
}
