# SkillProfileBuilder v1

`ISkillProfileBuilder.Build(IEnumerable<ErrorAnalysisResult>)` builds a deterministic,
in-memory profile for one user's sessions and one layout. The transient service
does not access repositories, SQL, clocks or external services, or mutate input.

`AggregatedSkillProfile` contains LayoutId, ContributingSessionCount and Sources.
Each SourceSkillProfile retains the original ResultType: 0 exercise, 1 testing.
These are not database skill SourceType values 1/2. There is no combined score.

Within a source, character counters are sums of TotalAttempts and ErrorCount;
ErrorRate is summed errors / summed attempts, using double division. Bigram
counters sum TotalOccurrences and ErrorOccurrences, with the analogous ratio.
No per-session rate is averaged. Directed expected/actual confusion pairs sum
Count independently; the opposite direction is a different key.

Each statistic has ContributingSessionCount: the number of distinct sessions
containing that key. Correct occurrences still contribute to character/bigram
session counts; confusion session counts require that confusion to occur.
Profile/source counts include valid empty-text sessions, even though those
sessions have no individual skill keys. Sources are ordered numerically; characters,
bigrams and expected/actual confusion keys use ordinal string ordering. Input
enumeration order does not affect the profile.

## Strict validation

The entire call fails with ArgumentException rather than returning a partial
profile when an analysis/session/collection is null, a session has diagnostics,
IDs are missing/nonpositive, ResultType is outside 0/1, layouts differ, or any
SessionId repeats anywhere in the call (including across sources and batches).
A null top-level argument throws ArgumentNullException. Duplicate sessions are
rejected even when their contents are identical; callers must supply disjoint
session sets. Invalid sessions are never silently treated as zero-error sessions.

Public statistic records are also validated: keys follow ErrorAnalyzer's single
non-surrogate UTF-16 unit rule (two units for a bigram); row keys must be unique
within each session. Attempts/occurrences must be positive, errors nonnegative,
and bigram errors cannot exceed occurrences. Every expected character must have
at least one correct attempt, matching the completed-session contract. Confusions
must be between different characters with positive counts and an expected
character present in character statistics. Per-character confusion sums must
equal its error count; bigrams must reference present target characters.

Successful attempts equal TotalAttempts - ErrorCount. Their sum reconstructs the
number of completed target positions N. Summed bigram occurrences must equal
max(0, N - 1). This is a consistency check, not reconstruction of target order.
All counter additions, including session counts and validation sums, are checked
32-bit integer arithmetic. OverflowException aborts the call; values never wrap
or saturate and no partial profile is returned.

Empty input (including empty analysis collections) returns null LayoutId, zero
sessions and no sources. No synthetic zero-denominator skill rows are produced.

## Limits

Analysis records contain no UserId or raw telemetry. The caller must use the
existing user-scoped retrieval and supply analyses for one user. The builder
cannot independently prove ownership, the absence of an adaptive origin when
input metadata is forged, or every spatial relationship within bigrams.
It preserves the ErrorAnalyzer Unicode restrictions and requires complete input
sessions. Deduplication covers one Build invocation, not previous invocations.
Database entities remain unchanged: occurrence statistics are not converted into
their existing attempt fields or persisted automatically. No latency, difficulty,
snapshot serialization, source weighting or adaptive generation is implemented.

## Verification

```powershell
dotnet test TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet -p:OutputPath=bin/TelemetryValidation/ --filter 'FullyQualifiedName~SkillProfileBuilder|FullyQualifiedName~ErrorAnalyzer|FullyQualifiedName~TypingTelemetry|FullyQualifiedName~UserResultCompletion'
```
