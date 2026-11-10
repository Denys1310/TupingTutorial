# Internal regular telemetry batches

`dbo.SelectRegularTypingTelemetryBatch(@UserId nvarchar(450), @LayoutId int,
@AfterSessionId int = 0, @BatchSize int = 100)` returns one flat result set.
User must be nonblank, layout positive, cursor nonnegative, and size 1–1000.
Invalid inputs throw SQL error 50000. Unknown user/layout combinations return no rows.

The session page is selected before events are joined. Only user-owned regular
results with ResultType 0 (exercise) or 1 (test), the requested layout, no adaptive
result reference, and at least one event qualify. No event limit is applied.

Columns: SessionId, UserResultId, LayoutId, StartedAt, CompletedAt, DurationMs,
TextSnapshot, ResultType, Id (event ID), TypingSessionContextId, SequenceNumber,
Position, ExpectedCharacter, ActualCharacter, EventType, ElapsedMs, KeyCode.
Rows are ordered by SessionId, SequenceNumber, Id. Repeated positions are preserved.
ResultType is the original 0/1 value, not skill SourceType 1/2.

`ITypingTelemetryRepository.GetRegularTypingTelemetryBatchAsync` groups rows into
sessions using one helper call and the existing event mapper. ReturnedSessionCount
counts sessions; NextAfterSessionId is the last returned ID (unchanged if empty).
MayHaveMore is true for a full page; it is conservative, so a final empty read may
be needed. Continue with the returned cursor and the same user/layout to retrieve
all eligible history that remains stable during the scan. A short page ends that scan.

This is keyset traversal, not a snapshot or a durable processing watermark.
Higher IDs that become visible can appear in later pages. A lower-ID session whose
transaction commits or whose upload arrives after its ID has been passed can be
missed in that traversal. Rescan from zero to recover late uploads/commits; future
aggregation must be repeat-safe. No finite scan can guarantee coverage of uploads
that have not committed yet. Do not infer upload order from identity allocation.
The normal SQL isolation level is retained; no cross-page snapshot is established.
Complete event retrieval assumes writes follow the single-batch upload procedure.

Cancellation is checked before opening the reader and passed to ReadAsync.
ISprocHelper cannot cancel connection opening or initial command execution; it is
unchanged. The session limit bounds session count, not memory/event count. Existing
session and event indexes are reused; large-history query plans need live validation.
No endpoint, handler, schema migration, or algorithm is added for this internal stage.

## Verification

From the Backend root:

```powershell
dotnet test TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet -p:OutputPath=bin/TelemetryValidation/ --filter 'FullyQualifiedName~TypingTelemetry|FullyQualifiedName~UserResultCompletion'
sqlcmd -S '(localdb)\mssqllocaldb' -d TypingTutorial -E -b -f 65001 -i '..\TouchTypingTrainerDb\Sprocs\telemetry\SelectRegularTypingTelemetryBatch.sql'
sqlcmd -S '(localdb)\mssqllocaldb' -d TypingTutorial -E -b -f 65001 -i 'TouchTupingTrainerBackend.Tests\Integration\regular-typing-telemetry-batch.sql'
```

Use a development database with the current schema and two users, two layouts,
an exercise and testing material. The SQL script rolls back fixture rows, but
identity counters can advance. Run without concurrent fixture writers. SQL tests
must be executed separately; mocked repository tests do not validate SQL filtering.
