using System.Data.Common;

namespace TouchTypingTrainerBackend.Mappers
{
    /// <summary>
    /// Maps database reader rows to Course entities.
    /// </summary>
    public static class CourseMapper
    {
        /// <summary>
        /// Maps a Course.
        /// </summary>
        /// <param name="dr">A reader.</param>
        /// <returns>Mapped course.</returns>
        public static Course Map(DbDataReader dr)
        {
            return new Course
            {
                Id = dr.GetInt32(dr.GetOrdinal("Course_UID")),
                Title = dr.GetString(dr.GetOrdinal("Title")),
                Description = dr.GetString(dr.GetOrdinal("Description")),
                LayoutId = dr.GetInt32(dr.GetOrdinal("LayoutFID"))
            };
        }
    }
}
