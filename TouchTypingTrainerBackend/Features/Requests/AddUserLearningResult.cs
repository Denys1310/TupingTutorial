namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to add a user learning result.
/// </summary>
public class AddUserLearningResult : IRequest
{
    /// <summary>
    /// Gets user's identifier.
    /// </summary>
    public string UserId { get; private set; }

    /// <summary>
    /// Gets user's learning result.
    /// </summary>
    public LearningResult LearningResult { get; private set; }

    public AddUserLearningResult(string userId, LearningResult learningResult)
    {
        UserId = userId;
        LearningResult = learningResult;
    }
}
