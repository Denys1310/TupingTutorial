using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Exercise entities.
    /// </summary>
    public static class ExerciseMapper
    {
        /// <summary>
        /// Maps an exercise.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped exercise.</returns>
        public static Exercise Map(DbDataReader dr)
        {
            string titleColumn = "Title";

            try
            {
                dr.GetOrdinal(titleColumn);
            }
            catch(IndexOutOfRangeException)
            {
                titleColumn = "Exercise_Title";
            }

            return new Exercise
            {
                Id = dr.GetInt32(dr.GetOrdinal("Exercise_UID")),
                Title = dr.GetString(dr.GetOrdinal(titleColumn)),
                StudySet = dr.GetString(dr.GetOrdinal("StudySet")),
                LessonId = dr.GetInt32(dr.GetOrdinal("LessonFID"))
            };
        }
    }
}
