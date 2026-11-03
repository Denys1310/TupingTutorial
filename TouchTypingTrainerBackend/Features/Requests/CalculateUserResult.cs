using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

/// <summary>
/// Represents a request to calculete user result.
/// </summary>
public class CalculateUserResult : IRequest<UserResult>
{
    /// <summary>
    /// Gets the resourse (test set or exercise set).
    /// </summary>
    public string Resourse { get; private set; }

    /// <summary>
    /// Gets the mistakes count.
    /// </summary>
    public int MistakesCount { get; private set; }

    /// <summary>
    /// Gets the duration.
    /// </summary>
    public int Duration { get; private set; }

    public CalculateUserResult(string resourse,
        int mistakesCount,
        int duration)
    {
        Resourse = resourse;
        MistakesCount = mistakesCount;
        Duration = duration;
    }
}
