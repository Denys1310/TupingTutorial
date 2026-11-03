using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Controllers;

/// <summary>
/// Tutorial API controller.
/// </summary>
[Authorize]
[Route("api/[controller]")]
[ApiController]
public class TutorialController(IMediator _mediator) : ControllerBase
{
    /// <summary>
    /// Gets all courses.
    /// </summary>
    [HttpGet("get-courses")]
    public async Task<List<Course>> GetCourses()
    {
        return await _mediator.Send(new GetCourses());
    }

    /// <summary>
    /// Returns a course by id. The course includes lessons with exercises.
    /// </summary>
    /// <param name="courseId">A course identifier.</param>
    [HttpGet("get-course-with-lessons-and-exercises")]
    public async Task<Course> GetCourseWithIncludes(int courseId)
    {
        Course course = await _mediator.Send(
            new GetCourseById(courseId, includeLessonsWithExercises: true));

        return course;
    }

    /// <summary>
    /// Returns a course by id.
    /// </summary>
    /// <param name="courseId">A course identifier.</param>
    [HttpGet("get-course")]
    public async Task<Course> GetCourse(int courseId)
    {
        Course course = await _mediator.Send(
            new GetCourseById(courseId, includeLessonsWithExercises: false));

        return course;
    }

    /// <summary>
    /// Gets user-related learning results.
    /// </summary>
    /// <param name="courseId">Course identifier.</param>
    [HttpGet("get-learning-results")]
    public async Task<List<LearningResult>> GetLearningResults(int courseId)
    {
        string userId = await _mediator.Send(new GetUserId());
        var results = await _mediator.Send(new GetUserLearningResults(userId, courseId));

        return results;
    }

    /// <summary>
    /// Gets current user exercise
    /// </summary>
    /// <param name="courseId">Course identifier.</param>
    /// <param name="exerciseId">Exercise identifier.</param>
    [HttpGet("get-current-exercise")]
    public async Task<IActionResult> GetCurrentUserExercise(int courseId, int? exerciseId)
    {
        string userId = await _mediator.Send(new GetUserId());
        var exercise = await _mediator.Send(new GetCurrentExercise(userId, courseId, exerciseId));

        return exercise is not null ? Ok(exercise) : NotFound();
    }

    /// <summary>
    /// Completes typing exercise.
    /// </summary>
    /// <param name="request">Exercise complete request.</param>
    [HttpPost("complete-exercise")]
    public async Task<LearningResult> CompleteExercise([FromBody] ExerciseCompleteRequest request)
    {
        var result = await _mediator.Send(new CalculateUserResult(
            request.Exercise.StudySet,
            request.MistakesCount,
            request.Duration));

        var learningResult = new LearningResult()
        {
            Accuracy = result.Accuracy,
            Speed = result.Speed,
            ExerciseId = request.Exercise.Id,
            Exercise = new Exercise()
            {
                Id = request.Exercise.Id
            }
        };

        string userId = await _mediator.Send(new GetUserId());

        await _mediator.Send(new AddUserLearningResult(userId, learningResult));
        await _mediator.Send(new UpsertUserCourseProgress(userId, request.CourseId));

        return learningResult;
    }

    /// <summary>
    /// Registers new user-course.
    /// </summary>
    /// <param name="courseId">Course identifier.</param>
    [HttpPost("register-user-course")]
    public async Task<IActionResult> RegisterUserCourse(int courseId)
    {
        string userId = await _mediator.Send(new GetUserId());
        await _mediator.Send(new UpsertUserCourseProgress(userId, courseId));

        return Ok();
    }

    /// <summary>
    /// Gets user-related courses.
    /// </summary>
    [HttpGet("get-user-courses")]
    public async Task<List<Course>> GetUserCourses()
    {
        string userId = await _mediator.Send(new GetUserId());
        var courses = await _mediator.Send(new GetUserCourses(userId));

        return courses;
    }

    /// <summary>
    /// Gets related layout keys for course.
    /// </summary>
    /// <param name="courseId">Course identifier</param>
    [HttpGet("get-course-layout-keys")]
    public async Task<List<LayoutKey>> GetCourseLayoutKeys(int courseId)
    {
        return await _mediator.Send(new GetCourseLayoutKeys(courseId));
    }

    /// <summary>
    /// Gets all layouts.
    /// </summary>
    [HttpGet("get-layouts")]
    public async Task<List<Layout>> GetAllLayouts()
    {
        return await _mediator.Send(new GetAllLayouts());
    }
}
