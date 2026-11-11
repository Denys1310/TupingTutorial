namespace TouchTypingTrainerBackend.Models;

public enum RegularSkillProfileRebuildStatus { Persisted, NoTelemetry }

public record RegularSkillProfileRebuildResult(
    RegularSkillProfileRebuildStatus Status, int? SnapshotId = null, DateTime? PersistedAt = null);
