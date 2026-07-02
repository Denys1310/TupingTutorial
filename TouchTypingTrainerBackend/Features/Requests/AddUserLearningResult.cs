namespace TouchTypingTrainerBackend.Features.Requests;

public class AddUserLearningResult : IRequest
{
    public string UserId { get; private set; }
    public LearningResult LearningResult { get; private set; }
    public AddUserLearningResult(string userId, LearningResult learningResult)
    {
        UserId = userId;
        LearningResult = learningResult;
    }
}
