namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve a course by the identifier.
/// </summary>
public class GetCourseById : IRequest<Course>
{
    /// <summary>
    /// Gets the course identifier.
    /// </summary>
    public int CourseId { get; private set; }

    /// <summary>
    /// Gets the value indicating whether lessons with exercises should be included or not.
    /// </summary>
    public bool IncludeLessonsWithExercises { get; private set; }

    public GetCourseById(int courseId, bool includeLessonsWithExercises)
    {
        CourseId = courseId;
        IncludeLessonsWithExercises = includeLessonsWithExercises;
    }
}
