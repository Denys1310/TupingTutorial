using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

/// <summary>
/// Pure target selection. A future generation orchestrator must enforce eligibility:
/// at least nine completed lessons OR three completed tests (not nine exercise results).
/// </summary>
public interface IAdaptationEngine
{
    AdaptationDecision CreatePlan(AdaptationInput input, AdaptationOptions options);
}
