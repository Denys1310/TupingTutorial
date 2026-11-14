using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Features.Requests;

public record GetAdaptiveGenerationEligibility(string UserId) : IRequest<AdaptiveEligibility>;
public record GenerateAdaptiveBatch(string UserId, int LayoutId) : IRequest<AdaptiveExerciseBatch>;
public record GetAdaptiveBatch(string UserId, Guid BatchId) : IRequest<AdaptiveExerciseBatch?>;
