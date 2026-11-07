# Typing Telemetry API implementation report

## Files and architecture

The API follows Controller -> MediatR -> Repository -> ISprocHelper -> SQL Server.
Both regular and adaptive results are supported. All table columns match the final
schema through migration 23. No navigation properties or mapping libraries were added.

Created backend files (relative to TouchTypingTrainerBackend/):

- Entities/TypingSessionContext.cs and Entities/TypingEvent.cs: complete SQL rows, correct int/long/byte/DateTime/string types and nullability.
- Models/TypingSessionContextCreateRequest.cs: exactly one regular/adaptive result reference and session fields.
- Models/TypingEventCreateRequest.cs and Models/TypingEventsInsertRequest.cs: typed event batch, without client-encoded JSON.
- Models/TypingSessionDetailRequest.cs: shared positive SessionId route input for both retrieval routes and event submission.
- Models/TypingEventsInsertedResponse.cs: actual InsertedCount response.
- Mappers/TypingSessionContextMapper.cs and Mappers/TypingEventMapper.cs: static reader mappings using typed getters and IsDBNull, preserving Unicode and stored timestamps.
- Repositories/ITypingTelemetryRepository.cs and Repositories/TypingTelemetryRepository.cs: all four user-scoped operations.
- Features/Requests/CreateTypingSessionContext.cs, InsertTypingEvents.cs, GetTypingSessionContextById.cs and GetTypingEventsBySessionId.cs.
- Features/Handlers/CreateTypingSessionContextHandler.cs, InsertTypingEventsHandler.cs, GetTypingSessionContextByIdHandler.cs and GetTypingEventsBySessionIdHandler.cs.
- Controllers/TypingTelemetryController.cs and Controllers/TypingTelemetryExceptionFilter.cs.

Modified backend files:

- Program.cs: scoped ITypingTelemetryRepository registration. Existing assembly scanning discovers all four handlers.
- Helpers/AdaptiveSwaggerOperationFilter.cs: telemetry operations use the existing Bearer security documentation.

Created test files (relative to TouchTupingTrainerBackend.Tests/):

- Mappers/TypingTelemetryMapperTest.cs
- Models/TypingTelemetryValidationTest.cs
- Repositories/TypingTelemetryRepositoryTest.cs
- MediatorHandlers/TypingTelemetryHandlersTest.cs
- Controllers/TypingTelemetryExceptionFilterTest.cs
- Integration/TypingTelemetryHttpTest.cs
- Integration/typing-telemetry.sql: manually executable rollback-only SQL validation.

Modified Integration/AdaptiveHttpFixture.cs: registers a strict telemetry repository
mock for HTTP tests using the existing Kestrel, Identity bearer, and MediatR setup.
This report is also new. No packages, database schema/procedures, frontend, helper,
legacy completion, progress, skills, snapshots or adaptive behavior were changed.

## Controllers and HTTP contracts

All endpoints require [Authorize]. Missing identity claims also return 401.

| Method | Route | Response |
| --- | --- | --- |
| POST | /api/typing-telemetry/sessions | 201 with {"id":42}; Location resolves to GET session |
| POST | /api/typing-telemetry/sessions/{sessionId:int}/events | 200 with {"insertedCount":2} |
| GET | /api/typing-telemetry/sessions/{sessionId:int} | 200 with session; 404 if absent/inaccessible |
| GET | /api/typing-telemetry/sessions/{sessionId:int}/events | 200 with sequence-ordered events; [] if no accessible events |

Invalid inputs return 400. SQL validation/integrity errors 50000, 547, 2601, 2627,
8152, 2628 and 8115 return sanitized 400 ProblemDetails. Unexpected persistence or
return-contract failures return sanitized 500 ProblemDetails. A telemetry-only
exception filter logs internal details server-side; SQL messages never reach clients.

SQL datetime2 stores no timezone. Requests require explicit UTC; reader mappers
preserve stored wall-clock values (SqlClient returns DateTimeKind.Unspecified).
No timestamp rounding or Unicode normalization occurs.

## Validation

Session: exactly one positive result reference, positive LayoutId, explicit UTC
timestamps ending in Z with millisecond precision, completion >= start, nonnegative
DurationMs, non-null TextSnapshot. Required JSON fields cannot be omitted. Empty
text is allowed and duration need not equal the timestamp difference, matching SQL.

Batch: non-null/nonempty collection, no null events, unique nonnegative sequence
numbers, nonnegative positions and elapsed time, EventType 0 Input / 1 Backspace /
2 Delete, nullable KeyCode <= 100 UTF-16 code units. ExpectedCharacter and
ActualCharacter remain unrestricted nullable strings, matching nvarchar(max).
ElapsedMs must be nondecreasing by SequenceNumber, regardless of array order.
Repeated times, sequence gaps and out-of-order batches remain allowed. SQL checks
ordering against the complete existing timeline and rejects cross-batch duplicates.
No text-length position cap or duration-relative elapsed limit is invented.
Mutation handlers repeat DTO validation before repository calls. API route models
validate positive session IDs. No input is silently truncated.

## Authentication and ownership

The controller obtains UserId through GetUserId/GetUserIdHandler, which reads
ClaimTypes.NameIdentifier. Only that identity enters internal MediatR requests and
SQL parameters. Body models exclude UserId and generated IDs, and reject unknown
JSON members. Query-string UserId values have no effect.

All four procedures enforce ownership. Legacy ownership uses UserResult.UserFID;
adaptive ownership checks AdaptiveExerciseResult.UserId plus the matching
AdaptiveExercise owner. Session insertion checks ownership within INSERT; event
insertion checks under transaction locks. Foreign/missing writes return the same
sanitized 400. Foreign/missing session reads return 404; event reads return [].
No separate authentication system or skill/result/progress updates were added.

## Exact SQL parameter and JSON contracts

Inspected source: TouchTypingTrainerDb/Sprocs/telemetry/*.sql, finalized Tables/,
Keys/adaptive_typing_keys.sql and shared-session migration 22 through migration 23.
Deployed parameter metadata was checked in the configured local database.

| Procedure | Parameters | Reader result |
| --- | --- | --- |
| dbo.InsertTypingSessionContext | @UserId nvarchar(450), @LayoutId int, @StartedAt datetime2(3), @CompletedAt datetime2(3), @DurationMs bigint, @TextSnapshot nvarchar(max), @UserResultId int = NULL, @AdaptiveExerciseResultId int = NULL | One row: Id int |
| dbo.InsertTypingEvents | @TypingSessionContextId int, @UserId nvarchar(450), @EventsJson nvarchar(max) | One row: InsertedCount int |
| dbo.SelectTypingSessionContextById | @Id int, @UserId nvarchar(450) | Zero/one row with all eight session columns |
| dbo.SelectTypingEventsBySessionId | @TypingSessionContextId int, @UserId nvarchar(450) | All event columns, ORDER BY SequenceNumber, Id |

All operations use ExecuteReaderAsync. Generated Id and InsertedCount use GetInt32;
missing return rows raise contract errors. Nullable result parameters use
DBNull.Value. Parameters explicitly use NVarChar size 450 or -1, DateTime2 scale 3,
Int and BigInt. Readers are disposed before returning; no concurrent helper calls
occur. ISprocHelper and SprocHelper remain unchanged.

The repository serializes the event collection exactly once using default
System.Text.Json options: a PascalCase JSON array with explicit nulls, independent
of HTTP camelCase settings. Unicode escapes are lossless. Exact case-sensitive SQL
property names are SequenceNumber, Position, ExpectedCharacter, ActualCharacter,
EventType, ElapsedMs and KeyCode. No wrapper, UserId or generated ID enters the array.

```json
[{"SequenceNumber":0,"Position":0,"ExpectedCharacter":"ї😀","ActualCharacter":null,"EventType":0,"ElapsedMs":100,"KeyCode":null}]
```

## Swagger/Postman verification

1. Run the API in Development; open Swagger and confirm all four telemetry operations have Bearer security.
2. Authenticate an existing user at /login?useCookies=false. Use accessToken in Swagger Authorize or Authorization: Bearer <accessToken> in Postman.
3. Obtain an owned regular/adaptive result ID from an existing completion and result listing or database verification. Legacy insertion currently returns no generated result ID; that behavior is unchanged. Substitute real result/layout IDs below.
4. POST /api/typing-telemetry/sessions using the session body below. Verify 201, integer id and a resolvable Location.
5. POST the typed batch below to /api/typing-telemetry/sessions/{id}/events. Verify 200 and insertedCount 2.
6. GET /api/typing-telemetry/sessions/{id}; check stored session values. Unknown IDs return 404.
7. GET /api/typing-telemetry/sessions/{id}/events; verify sequence ordering. An owned session without events returns [].
8. Verify exact Unicode, supplementary characters, combining sequences and null fields survive retrieval.
9. Verify 400 for both/neither result references, nonpositive IDs, non-UTC/reversed/overprecision timestamps, negative duration, empty/null batches, duplicates, negative positions/elapsed, unsupported type, elapsed regression, omitted required fields, and oversized KeyCode. Rejected batches must insert no subset.
10. Authenticate a second user. Attempt creation against the first user's regular and adaptive results, insertion into its sessions, and both reads. Expect sanitized 400 for writes, 404 for session reads and [] for event reads. Anonymous calls return 401. Verify skills, results, progress and snapshots remain unchanged.

Session body:

```json
{
  "userResultId": 123,
  "adaptiveExerciseResultId": null,
  "layoutId": 1,
  "startedAt": "2026-11-06T12:00:00.000Z",
  "completedAt": "2026-11-06T12:00:01.000Z",
  "durationMs": 1000,
  "textSnapshot": "їa"
}
```

For adaptive results, use userResultId null and an owned adaptiveExerciseResultId.
Existing unique indexes allow only one telemetry session per result.

HTTP batch body (camelCase; repository converts casing for SQL):

```json
{
  "events": [
    {"sequenceNumber":0,"position":0,"expectedCharacter":"ї","actualCharacter":"ї","eventType":0,"elapsedMs":100,"keyCode":null},
    {"sequenceNumber":1,"position":1,"expectedCharacter":"a","actualCharacter":"a","eventType":0,"elapsedMs":200,"keyCode":"KeyA"}
  ]
}
```

## Build, tests and database validation

- Initial dotnet build and all 299 tests passed before the final additional cases.
- A running backend subsequently locked bin/Debug output. Final validation uses an isolated output directory without stopping that process:

```powershell
dotnet build TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet -p:OutputPath=bin/TelemetryValidation/
dotnet test TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet -p:OutputPath=bin/TelemetryValidation/
```

Final incremental build succeeded with 0 warnings and 0 errors; all 313 tests
passed (0 failed/skipped). Initial full builds reported existing unrelated warnings.
Coverage includes mappings, Unicode/nulls, numeric precision, exact SQL parameters,
JSON array/casing/nulls, generated IDs, inserted counts, missing return rows,
handler calls, identity propagation, validation, HTTP status codes, authorization,
missing/foreign/empty sessions, sanitized SQL errors, ordering and Swagger.
The HTTP tests prove assembly handler discovery and pipeline wiring with mocked
persistence; they do not alone prove database ownership.

Live SQL validation ran against (localdb)\mssqllocaldb, database TypingTutorial,
with all four procedures deployed. All seven scenarios passed: successful regular
and adaptive round trips, generated Id and InsertedCount, timestamps/Unicode/nulls,
read isolation; foreign regular/adaptive creation; foreign regular/adaptive event
writes; duplicate sequences; and cross-batch elapsed regression. Actual selector
output showed sequence order 0,2 despite reverse input-array order. Every test row
rolled back; identity counters may advance.

```powershell
sqlcmd -S '(localdb)\mssqllocaldb' -d TypingTutorial -E -b -f 65001 -i TouchTupingTrainerBackend.Tests\Integration\typing-telemetry.sql
```

No implementation blockers remain. Deployment requires migration 23 and the four
procedures. Full HTTP-to-live-database exercise flows and concurrent ingestion
stress tests were not executed; use the walkthrough for end-to-end verification.
Git diff review includes new files (which remain untracked until staged); no
unrelated source changes or new packages are intended.
The final change set contains 29 new files and 3 modified existing files.
Whitespace checks passed for both tracked changes and each new file.
