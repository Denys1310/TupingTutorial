namespace TouchTypingTrainerBackend.Entities;

/// <summary>
/// The user's learning result.
/// </summary>
public class LearningResult
{
    /// <summary>
    /// Learning result identifier.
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
    /// Related exercise identifier.
    /// </summary>
    public int ExerciseId { get; set; }

    /// <summary>
    /// Related exercise.
    /// </summary>
    public Exercise Exercise { get; set; }

    /// <summary>
    /// Date the user took an exercise.
    /// </summary>
    public DateOnly CreatedAt { get; set; }
}
