using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Progress entities.
    /// </summary>
    public static class ProgressMapper
    {
        /// <summary>
        /// Maps an user course progress.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped UserCourseProgress.</returns>
        public static Progress Map(DbDataReader dr)
        {
            return new Progress
            {
                Id = dr.GetInt32(dr.GetOrdinal("UserCourseProgress_UID")),
                IsCompleted = dr.GetBoolean(dr.GetOrdinal("IsCompleted")),
                CurrentExerciseId = dr.GetInt32(dr.GetOrdinal("CurrentExerciseFID")),
                CurrentLessonId = dr.GetInt32(dr.GetOrdinal("CurrentLessonFID")),
                CourseId = dr.GetInt32(dr.GetOrdinal("CourseFID")),
                UserFID = dr.GetString(dr.GetOrdinal("UserFID"))
            };
        }
    }
}
