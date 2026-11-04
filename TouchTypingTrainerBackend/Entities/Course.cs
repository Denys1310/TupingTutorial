namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// The Course entity.
    /// </summary>
    public class Course
    {
        /// <summary>
        /// Course identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Course title.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Course description.
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// Related layout identifier.
        /// </summary>
        public int LayoutId { get; set; }

        /// <summary>
        /// Course lessons.
        /// </summary>
        public List<Lesson> Lessons { get; set; }
    }
}
