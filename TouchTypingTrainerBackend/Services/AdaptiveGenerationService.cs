using Microsoft.Extensions.Options;
using TouchTypingTrainerBackend.Models;

namespace TouchTypingTrainerBackend.Services;

public interface IAdaptiveGenerationService
{
    Task<AdaptiveExerciseBatch> GenerateAsync(string userId, int layoutId, CancellationToken cancellationToken = default);
}

public sealed class AdaptiveGenerationService(IAdaptiveGenerationRepository inputs, ISkillStatisticsRepository statistics,
    IRegularSkillProfileRebuilder rebuilder, IAdaptationEngine adaptation, IBatchExerciseGenerator generator,
    IBatchGenerationValidator validator, IAdaptiveBatchRepository batches, IOptions<AdaptiveGenerationOptions> options)
    : IAdaptiveGenerationService
{
    public async Task<AdaptiveExerciseBatch> GenerateAsync(string userId, int layoutId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        cancellationToken.ThrowIfCancellationRequested();
        if (layoutId <= 0) throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InvalidLayout);
        var keys = await inputs.GetLayoutCharactersAsync(layoutId, cancellationToken);
        if (keys is null) throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InvalidLayout);
        if (!options.Value.Layouts.TryGetValue(layoutId, out var policy) || policy is null
            || string.IsNullOrWhiteSpace(policy.Language) || string.IsNullOrEmpty(policy.AllowedCharacters))
            throw new AdaptiveGenerationException(AdaptiveGenerationFailure.MissingLayoutPolicy);
        var allowed = policy.AllowedCharacters.Select(c => c.ToString()).ToArray();
        if (allowed.Any(c => c != " " && !keys.Contains(c, StringComparer.Ordinal)))
            throw new AdaptiveGenerationException(AdaptiveGenerationFailure.MissingLayoutPolicy);
        // Exercise the authoritative mapper's policy checks before any statistics work or provider call.
        var stages = Enum.GetValues<AdaptationExerciseType>()
            .Select((type, i) => new AdaptationExerciseSpecification(i + 1, type)).ToArray();
        try { BatchGenerationRequestMapper.Map(new(layoutId, policy.Language, "1", [], [], stages), allowed); }
        catch (ArgumentException) { throw new AdaptiveGenerationException(AdaptiveGenerationFailure.MissingLayoutPolicy); }

        var eligibility = await inputs.GetEligibilityAsync(userId, cancellationToken);
        if (!eligibility.IsEligible) throw new AdaptiveGenerationException(AdaptiveGenerationFailure.Ineligible);
        cancellationToken.ThrowIfCancellationRequested();

        // Freeze the scope-specific cutoff before scanning. Never fall back to historical evidence.
        AggregatedSkillProfile profile;
        try
        {
            var cutoff = await batches.GetLatestCreatedAtAsync(userId, layoutId, cancellationToken);
            if (cutoff.HasValue)
                profile = await rebuilder.BuildAfterAsync(userId, layoutId, cutoff.Value, cancellationToken);
            else
            {
                var rebuilt = await rebuilder.RebuildAsync(userId, layoutId, "1", cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (rebuilt.Status == RegularSkillProfileRebuildStatus.NoTelemetry)
                    throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InsufficientEvidence);
                var snapshots = await statistics.GetSkillProfileSnapshotsAsync(userId, layoutId);
                cancellationToken.ThrowIfCancellationRequested();
                var snapshot = snapshots.FirstOrDefault(s => s.Id == rebuilt.SnapshotId);
                if (snapshot is null || snapshot.UserId != userId || snapshot.LayoutId != layoutId || snapshot.AlgorithmVersion != "1")
                    throw new InvalidOperationException("Missing rebuilt snapshot.");
                profile = RegularSkillProfileBaseline.Read(snapshot.ProfileData, layoutId);
            }
        }
        catch (InvalidOperationException) { throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InvalidProfile); }

        var decision = adaptation.CreatePlan(new(profile, layoutId, policy.Language, allowed), new AdaptationOptions());
        if (decision.Status != AdaptationStatus.PlanCreated || decision.Plan is null)
            throw new AdaptiveGenerationException(decision.Status == AdaptationStatus.NoProblematicTargets
                ? AdaptiveGenerationFailure.NoProblematicTargets : AdaptiveGenerationFailure.InsufficientEvidence);
        var request = BatchGenerationRequestMapper.Map(decision.Plan, allowed);
        cancellationToken.ThrowIfCancellationRequested();
        var generated = await generator.GenerateAsync(request, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        // Protect persistence even when a different generator implementation is registered.
        if (!validator.Validate(request, generated).IsValid)
            throw new AdaptiveGenerationException(AdaptiveGenerationFailure.InvalidGeneratedBatch);
        cancellationToken.ThrowIfCancellationRequested();
        return await batches.InsertAsync(userId, Guid.NewGuid(), request, generated, cancellationToken);
    }
}
