using TouchTypingTrainerBackend.Entities;

namespace TouchTypingTrainerBackend.Models;

public class NewTestingResultRequest
{
    public string userId { get; set; }
    public int testId { get; set; }
    public TestingResult Result { get; set; }
}
