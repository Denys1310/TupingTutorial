using MediatR;
using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Features.Requests;

public class GetCourseById : IRequest<Course>
{
    public int CourseId { get; private set; }
    public bool IncludeLessonsWithExercises { get; private set; }

    public GetCourseById(int courseId, bool includeLessonsWithExercises)
    {
        CourseId = courseId;
        IncludeLessonsWithExercises = includeLessonsWithExercises;
    }
}
