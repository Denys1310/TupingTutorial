using Microsoft.AspNetCore.Identity;

namespace TouchTypingTrainerBackend.Entities
{
    /// <summary>
    /// User course progress entity.
    /// </summary>
    public class Progress
    {
        /// <summary>
        /// User course progress identifier.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Progress flag that indicates whether the course has been completed or not.
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// Related to progress current exercise identifier.
        /// </summary>
        public int CurrentExerciseId { get; set; }

        /// <summary>
        /// Related to progress current exercise.
        /// </summary>
        public Exercise CurrentExercise { get; set; }

        /// <summary>
        /// Related to progress current lesson identifier.
        /// </summary>
        public int CurrentLessonId { get; set; }

        /// <summary>
        /// Related to progress current lesson.
        /// </summary>
        public Lesson CurrentLesson { get; set; }

        /// <summary>
        /// Related to progress course identifier.
        /// </summary>
        public int CourseId { get; set; }

        /// <summary>
        /// Related to progress course.
        /// </summary>
        public Course Course { get; set; }

        /// <summary>
        /// Related to progress user identifier.
        /// </summary>
        public string UserFID { get; set; }

        /// <summary>
        /// Related to progress user.
        /// </summary>
        public IdentityUser User { get; set; }
    }
}
