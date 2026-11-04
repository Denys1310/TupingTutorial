using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to LearningResult entities.
    /// </summary>
    public static class LearningResultMapper
    {
        /// <summary>
        /// Maps learning result.
        /// </summary>
        /// <param name="dr">A reader.</param>
        public static LearningResult Map(DbDataReader dr)
        {
            return new LearningResult
            {
                Id = dr.GetInt32(dr.GetOrdinal("UserResult_UID")),
                Accuracy = dr.GetFloat(dr.GetOrdinal("Accuracy")),
                Speed = dr.GetInt32(dr.GetOrdinal("Speed")),
                ExerciseId = dr.GetInt32(dr.GetOrdinal("ExerciseFID")),
                CreatedAt = dr.GetFieldValue<DateOnly>(dr.GetOrdinal("CreatedAt"))
            };
        }
    }
}
