namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to retrieve all user's learning results.
/// </summary>
public class GetUserLearningResults : IRequest<List<LearningResult>>
{
    public string UserId { get; private set; }
    public int CourseId { get; private set; }

    public GetUserLearningResults(string userId, int courseId)
    {
        UserId = userId;
        CourseId = courseId;
    }
}
