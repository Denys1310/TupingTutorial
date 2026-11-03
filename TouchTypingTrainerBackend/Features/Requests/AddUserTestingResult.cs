namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to add a user testing result.
/// </summary>
public class AddUserTestingResult : IRequest
{
    /// <summary>
    /// Gets user's identifier.
    /// </summary>
    public string UserId { get; private set; }

    /// <summary>
    /// Gets the test identifier.
    /// </summary>
    public int TestId { get; private set; }

    /// <summary>
    /// Gets the testing result.
    /// </summary>
    public TestingResult Result { get; private set; }

    public AddUserTestingResult(string userId, int testId, TestingResult result)
    {
        UserId = userId;
        TestId = testId;
        Result = result;
    }
}
