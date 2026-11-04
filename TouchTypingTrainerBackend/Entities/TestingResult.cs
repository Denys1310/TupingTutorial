namespace TouchTypingTrainerBackend.Entities;

/// <summary>
/// The user's testing result.
/// </summary>
public class TestingResult
{
    /// <summary>
    /// Testing result identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Result accuracy.
    /// </summary>
    public float Accuracy { get; set; }

    /// <summary>
    /// Result speed.
    /// </summary>
    public int Speed { get; set; }

    /// <summary>
    /// Date the user took a test.
    /// </summary>
    public DateOnly CreatedAt { get; set; }
}
