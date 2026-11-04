using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Lesson entities.
    /// </summary>
    public static class LessonMapper
    {
        /// <summary>
        /// Maps a lesson.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped lesson.</returns>
        public static Lesson Map(DbDataReader dr)
        {
            string titleColumn = "Title";

            try
            {
                dr.GetOrdinal(titleColumn);
            }
            catch (IndexOutOfRangeException)
            {
                titleColumn = "Lesson_Title";
            }

            return new Lesson
            {
                Id = dr.GetInt32(dr.GetOrdinal("Lesson_UID")),
                Title = dr.GetString(dr.GetOrdinal(titleColumn)),
                Description = dr.GetString(dr.GetOrdinal("Description")),
                CourseId = dr.GetInt32(dr.GetOrdinal("CourseFID"))
            };
        }
    }
}
