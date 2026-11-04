namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// The exercise entity.
    /// </summary>
    public class Exercise
    {
        /// <summary>
        /// Exercise identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Exercise title.
        /// </summary>
        public string Title { get; set; }

        /// <summary>
        /// Exercise study set.
        /// </summary>
        public string StudySet { get; set; }

        /// <summary>
        /// Related to exercise lesson identifier.
        /// </summary>
        public int? LessonId { get; set; }

        /// <summary>
        /// Related to exercise lesson.
        /// </summary>
        public Lesson? Lesson { get; set; }
    }
}
