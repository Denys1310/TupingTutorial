# ErrorAnalyzer v1

`IErrorAnalyzer.Analyze(RegularTypingTelemetryBatch)` is synchronous, deterministic
and independent of persistence. It does not mutate telemetry. DI registers the
stateless implementation as transient, following the existing calculation service.

Output is per session, preserving SessionId, LayoutId and the original ResultType
(0 exercise, 1 test). It intentionally does not merge sources, layouts or sessions.
Only positive regular UserResultId references, no adaptive reference, and ResultType
0/1 are accepted. Ownership remains the responsibility of the existing user-scoped
retrieval: the analyzer has no user identity or database access.

For each expected character, TotalAttempts counts every input, ErrorCount counts
ordinal expected/actual mismatches, and ErrorRate is their double-precision ratio
in [0,1], not a percentage. Correct entry never removes earlier mistakes.
Confusions count directed expected-to-actual mismatches, including repeated ones.

Every adjacent pair of TextSnapshot positions is one bigram occurrence, including
overlapping pairs. Equal bigram strings are grouped. An occurrence is erroneous
if either target position had any incorrect attempt; it contributes at most one
error regardless of the number of mistakes. ErrorRate = ErrorOccurrences /
TotalOccurrences. A mistake at an interior position can affect both adjacent
occurrences. Text is never reconstructed from event expectations.

## Validation and indexing

Positions use zero-based .NET string indices (UTF-16 code units). V1 accepts only
single non-surrogate code units for expected/actual values and rejects snapshots
containing surrogate code units, including valid supplementary-plane pairs. This
avoids treating half of a surrogate pair as a character. BMP Cyrillic is supported.
Combining marks are separate code units, not graphemes; no normalization or case
folding is applied. Whitespace is an ordinary character. Character and bigram
outputs are sorted ordinally, as are the expected/actual confusion keys.

Events must already be in strictly increasing, nonnegative sequence order; gaps
are accepted and no reordering occurs. Sequence duplicates, event/session mismatch,
out-of-bounds positions, snapshot/expected mismatch, null/empty/multicode-unit
characters, null events and any EventType other than Input (0) are rejected.
Positions must start at zero and stay there through mistakes, advancing by one
only on correct input. Each position must finish correctly, and no later events
may return to a completed position. Empty text with no events is valid and yields
empty statistics; nonempty unfinished text is invalid.

Malformed sessions return IsValid=false, issue codes with sequence numbers where
applicable, and empty statistic lists. Valid sibling sessions still contribute
their own results. Duplicate session IDs within a batch invalidate every copy.
Null session records, missing text and invalid session/layout identities also
produce diagnostics. A null batch argument throws ArgumentNullException.
Diagnostics may cascade after malformed progression; they are not error-frequency
statistics. Callers must inspect Issues rather than interpret invalid sessions as
zero-error sessions.

No latency, elapsed-time validation, correction replay, cross-batch deduplication,
profile building, aggregation persistence or generation is performed. Future
multi-session aggregation must sum counts and recompute ratios, rather than
average the per-session rates. Input session completeness and user ownership
cannot be independently established by this pure service.

## Tests

From the Backend repository root:

```powershell
dotnet test TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet -p:OutputPath=bin/TelemetryValidation/ --filter 'FullyQualifiedName~ErrorAnalyzer|FullyQualifiedName~TypingTelemetry|FullyQualifiedName~UserResultCompletion'
```
