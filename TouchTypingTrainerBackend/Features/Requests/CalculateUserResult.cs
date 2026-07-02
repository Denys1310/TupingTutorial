using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

public class CalculateUserResult : IRequest<UserResult>
{
    public string Resourse { get; private set; }
    public int MistakesCount { get; private set; }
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
