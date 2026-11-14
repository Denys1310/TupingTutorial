using TouchTypingTrainerBackend.Models;
using TouchTypingTrainerBackend.Services;

namespace TouchTypingTrainerBackend.Features.Handlers;

public sealed class GetAdaptiveGenerationEligibilityHandler(IAdaptiveGenerationRepository repository)
    : IRequestHandler<GetAdaptiveGenerationEligibility, AdaptiveEligibility>
{
    public Task<AdaptiveEligibility> Handle(GetAdaptiveGenerationEligibility request, CancellationToken cancellationToken) =>
        repository.GetEligibilityAsync(request.UserId, cancellationToken);
}

public sealed class GenerateAdaptiveBatchHandler(IAdaptiveGenerationService service)
    : IRequestHandler<GenerateAdaptiveBatch, AdaptiveExerciseBatch>
{
    public Task<AdaptiveExerciseBatch> Handle(GenerateAdaptiveBatch request, CancellationToken cancellationToken) =>
        service.GenerateAsync(request.UserId, request.LayoutId, cancellationToken);
}

public sealed class GetAdaptiveBatchHandler(IAdaptiveBatchRepository repository)
    : IRequestHandler<GetAdaptiveBatch, AdaptiveExerciseBatch?>
{
    public Task<AdaptiveExerciseBatch?> Handle(GetAdaptiveBatch request, CancellationToken cancellationToken) =>
        repository.GetAsync(request.UserId, request.BatchId, cancellationToken);
}
