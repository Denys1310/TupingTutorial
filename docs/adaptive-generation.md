# Adaptive batch generation (Steps 7.5–7.7)

The authenticated workflow is Controller → MediatR → AdaptiveGenerationService → repositories/ISprocHelper → stored procedures. It reuses RegularSkillProfileRebuilder, ErrorAnalyzer, SkillProfileBuilder, AdaptationEngine, BatchGenerationRequestMapper, the existing OpenAI Responses adapter and BatchGenerationValidator. No frontend, telemetry ingestion, learning-result submission, adaptation scoring, source weights, observation thresholds, OpenAI prompt or response schema was changed.

## Eligibility and authoritative data

`dbo.SelectAdaptiveGenerationEligibility` implements the approved submission-based contract:

- A distinct lesson counts when it has at least one exercise and every exercise currently belonging to it has a user-owned ResultType=0 UserResult referencing that exercise, without a testing-material reference. Repeated submissions do not inflate this count.
- A user-owned ResultType=1 UserResult referencing an existing testing material, without an exercise reference, counts as one completed testing session. Retakes count separately. Anonymous test completions are not persisted and cannot count.
- Eligibility requires **9 completed lessons OR 3 completed tests**, across the user's history. Telemetry events, adaptive results, course progress cursors and empty lessons do not count.

These are completion submissions, not verified pass/fail events. The legacy schema has no pass/fail marker. Lesson completion is evaluated against the **current lesson structure** and may change when exercises are added, removed or moved. Existing submission behavior is unchanged. No additional completion table or accuracy threshold was introduced.

## Server-owned layout policy

No layout is enabled by default. Supply nonsecret configuration through the existing ASP.NET configuration providers, for example:

```json
{
  "AdaptiveGeneration": {
    "Layouts": {
      "2": {
        "Language": "en",
        "AllowedCharacters": "abcdefghijklmnopqrstuvwxyz ,."
      }
    }
  }
}
```

This is illustrative: first verify the actual LayoutId and its LayoutKeys. Every nonspace entry must exist as a normal or shift character in that layout. The policy explicitly selects letters, punctuation and ASCII space from those stored keys; no unsupported characters are added except explicitly configured ASCII space. Duplicate entries, surrogate/control characters, other whitespace, absent ASCII space and policies without word characters are rejected using the existing mapper. Language must be supplied explicitly and is never inferred from the layout name. Clients cannot override language, alphabet or targets. A nonexistent layout returns 400; missing/incompatible server policy returns 503 before generation.

OpenAI configuration remains documented in [openai-batch-generation.md](openai-batch-generation.md). API key and compatible model are required; do not commit credentials. No model probes or live API calls are part of automated testing.

## API and Postman examples

All new endpoints use `[Authorize]`, the existing Identity bearer authentication, and GetUserId via MediatR. In Postman select Bearer Token using the accessToken obtained from `/login?useCookies=false`. No UserId belongs in these requests.

| Method | Route | Result |
| --- | --- | --- |
| GET | `/api/adaptive-batches/eligibility` | 200 with user-specific completion counts and eligibility |
| POST | `/api/adaptive-batches` | 201 with a saved four-exercise batch and Location header |
| GET | `/api/adaptive-batches/{batchId}` | 200 owned batch; 404 for unknown or other-user batches |

POST body, Content-Type `application/json`:

```json
{"layoutId": 2}
```

Unknown body properties (including userId, language and target overrides) are rejected. Example eligibility response:

```json
{"completedLessons": 9, "completedTests": 0, "isEligible": true}
```

Batch response shape (exercise entry abbreviated; a successful response always contains all four):

```json
{
  "batchId": "11111111-1111-1111-1111-111111111111",
  "layoutId": 2,
  "exercises": [
    {"order": 1, "type": 0, "exercise": {
      "id": 123, "studySet": "...",
      "layoutId": 2, "strategy": "DeterministicAdaptation", "strategyVersion": "1",
      "targetCharacters": ["e", "h", "t"], "targetCombinations": ["he", "th"],
      "generationParameters": {}, "createdAt": "2026-11-11T12:00:00Z"
    }}
  ]
}
```

Types follow the existing numeric enum serialization: 0 IsolatedCharacters, 1 Combinations, 2 Words, 3 PracticalText. Orders are 1–4. Actual generationParameters contains the frozen backend request, including alphabet, language, per-stage targets and length constraints; it contains no credential or raw HTTP response. Existing per-exercise/result APIs still address saved exercise IDs. Responses omit UserId.

## Generation and persistence boundaries

1. Resolve the authenticated user, validate layout and server policy, and check eligibility.
2. Resolve the latest batch creation time independently for the user and layout. The existing header has no CreatedAt; derive each batch's time as MIN(AdaptiveExercise.CreatedAt), then take the latest batch time. With no batch, retain the existing full-history rebuild and exact v1 snapshot checks. Otherwise build a temporary profile only from sessions with CompletedAt strictly greater than the frozen cutoff; do not read snapshots or replace historical skill statistics. Both paths retain two-scan consistency checks. Missing evidence, fewer than 10 valid target observations, or no problematic targets stop without an OpenAI call.
3. Run the unchanged deterministic engine with defaults (regular weight 1.0, testing 1.5; maximum 3 characters/2 bigrams). Map the plan with the existing mapper.
4. Invoke IBatchExerciseGenerator once. Its production adapter parses and validates the response; the service validates again without another provider call, including when a substitute generator is registered.
5. Create a server-owned GUID and persist through one `dbo.InsertAdaptiveExerciseBatch` call. The repository also validates before its SQL boundary. There is no batch persistence until content passes validation.

Migration 24 adds an AdaptiveExerciseBatch header and nullable BatchId, ExerciseOrder and ExerciseType on existing AdaptiveExercise rows. Legacy rows keep NULL batch fields and existing query/history contracts continue unchanged. New rows retain UserId, LayoutId, StudySet, strategy/version, JSON target lists and frozen generation parameters in the existing columns. The header owns BatchId globally; a composite foreign key binds every batched row to that owner and layout. A unique filtered BatchId/order index and slot/type CHECK reject duplicates and mismatched slots.

The insert procedure validates four distinct expected slots/types and 40–80 UTF-16 units (`DATALENGTH/2`, including trailing spaces), inserts the header and four rows in one XACT_ABORT transaction, commits, then returns the saved rows ordered by slot. Any insertion failure rolls back the header and rows. Backend content validation remains authoritative for alphabet/coverage/structure; SQL does not attempt to reproduce the generation validator. Deploy the application with execute-only permissions on these procedures rather than direct table-write permissions. Direct administrative writes can bypass the four-row procedural invariant.

There is no SQL transaction held during OpenAI generation. The profile rebuild may independently persist an updated skill snapshot before a later generation failure; it does not change learning results or telemetry. Batch atomicity covers exercises and batch header, not the preceding profile refresh or remote provider processing.

## Errors, cancellation and concurrency

Errors use sanitized ProblemDetails with a stable `code`, without raw provider bodies, credentials, exception internals or stack traces:

| HTTP | Situation |
| --- | --- |
| 400 | Invalid request/layout/empty batch GUID |
| 401 | Anonymous or missing identity |
| 403 | Ineligible |
| 404 | Batch absent or owned by another user |
| 409 | Incompatible/conflicting profile or duplicate batch identifier |
| 422 | Insufficient valid evidence or no problematic targets |
| 502 | Invalid/refused/malformed generated output or other upstream failure |
| 503 | Missing layout/OpenAI configuration, provider authentication/rate limiting, SQL unavailable |
| 504 | Provider timeout |
| 499 | Cancellation observed before the HTTP connection closes |
| 500 | Unexpected application/persisted-contract failure |

The new repository commands propagate CancellationToken through ISprocHelper to connection opening, SQL execution and row reads. Existing helper signatures remain available to legacy callers. The existing profile rebuilder accepts cancellation and checks between operations, but its legacy snapshot/replace SQL command calls do not cancel in flight; cancellation is cooperative at those boundaries. No automatic retries, repair calls, polling, fallback models, distributed transactions or client idempotency key were introduced.

Concurrent generation attempts may legitimately produce different batches. The existing profile rebuild can reject an overlapping snapshot replacement before generation; this is not retried. Batch identifiers are server-generated; duplicate identifiers are rejected (SQL error 50001), never treated as a successful replay. Unique constraints arbitrate races. No per-user generation lock or rate limit is provided. A lost response or cancellation after remote processing/SQL commit can leave a billable request or saved batch whose identifier the client did not receive. The existing user-scoped exercise list still exposes those saved exercises; do not automatically resubmit.

## Manual database deployment

No migration or stored procedure is executed by application startup or tests. Review/back up the intended database and deploy with your normal database process:

1. Complete existing migrations 1–23 and required existing stored procedures, including ReplaceRegularSkillProfile and SelectSkillProfileSnapshots.
2. Run `TouchTypingTrainerDb/Migrations/24_add_adaptive_exercise_batches.sql` manually. Fresh Tables/Keys installations also require this incremental migration after their existing definitions; do not rerun earlier migrations over them.
3. Deploy the four new scripts in `TouchTypingTrainerDb/Sprocs/adaptive/`: InsertAdaptiveExerciseBatch, SelectAdaptiveExerciseBatch, SelectAdaptiveGenerationEligibility and SelectAdaptiveGenerationLayout. Set ANSI_NULLS and QUOTED_IDENTIFIER ON during procedure deployment, as required for filtered indexes.
4. Grant the application's existing database principal EXECUTE on the new procedures. Configure and review actual layout policies, then deploy the Backend. Do not remove old procedures or historical rows.

Legacy insert/list/detail and result procedures require no change. Migration 24 is transactional and skips an already-created batch header; manually investigate a pre-existing partial/incompatible schema rather than assuming it was repaired. Rollback/deletion of production history is not automated.

## Local verification and limits

```powershell
dotnet build TouchTypingTrainerBackendApp.sln --no-restore
dotnet test TouchTypingTrainerBackendApp.sln --no-restore
git diff --check
```

AdaptiveBatchHttpTest exercises the real authenticated HTTP/MediatR pipeline through eligibility, the real rebuilder/analyzer/profile builder, adaptation, request mapping, the real OpenAI adapter with mocked HTTP, validator, repository with fake SQL, API response and batch retrieval. Additional tests cover failure gates, ownership, rejection before persistence, cancellation and duplicate contract handling. Counts supplied by fake SQL do not prove SQL eligibility semantics or transaction correctness. Implementation validation: the solution built successfully and all 680 automated tests passed (44 new cases plus the previous 636). The existing Swagger test's operation count was updated from 9 to 12 while retaining its bearer-security assertions.

For real SQL verification, manually prepare a **new disposable** database named `AdaptiveBatchTest_*` with the existing schema/migrations, new procedures, two Identity fixture users without results, a layout/course and testing material. Run `TouchTypingTrainerDb/Validation/AdaptiveBatches.sql` only against that disposable database. It tests distinct current-lesson completion, partial/empty lessons, duplicate submissions, 3 tests, owner isolation, successful four-row persistence, duplicate rejection, cross-owner mutation rejection and rollback via an injected failing trigger. It intentionally retains fixtures; manually drop the disposable database after review. The guard is a naming safeguard, not proof that a database is disposable. No such SQL script is run by normal automated tests.

During this implementation only ScriptDom syntax parsing was used for SQL; no database scripts were applied or SQL rollback executed. Real SQL binding, deployment, rollback, isolation and concurrent database behavior remain unverified. No paid OpenAI requests were executed. The separately reported prior live smoke test does not establish success of this new complete workflow. The orchestrator uses profile AlgorithmVersion `"1"`, separately from the strategy version. Legacy snapshots with a different version identifier (including `"v1"`) are rejected rather than silently relabeled; incompatible versions require an explicit migration policy.

## Statistics cutoff deployment and limits

Deploy the updated existing `TouchTypingTrainerDb/Sprocs/adaptive/SelectAdaptiveExerciseBatch.sql` before this application version. Its optional LayoutId mode returns the latest scoped batch creation time; existing BatchId reads retain their result shape. No schema migration or data rewrite is required. The procedure source is in the sibling database repository.

The cutoff uses creation of the batch's first persisted exercise because the existing batch header has no timestamp. Legacy exercises without a batch do not establish a cutoff. Equal timestamps are excluded. Sessions starting before the cutoff and completing afterward contribute all their events. Adaptive result telemetry remains excluded by the existing regular/testing source policy. Eligibility still uses lifetime completion counts; evidence thresholds use only the selected profile, with no historical fallback.

Subsequent generation never reads persisted skill counters or snapshots, preventing historical evidence from returning through those paths. The full-history rebuilder remains available unchanged for historical analytics. The scanner still reads and validates historical session/event structure and compares two complete scans; filtering is applied before error analysis. This preserves pagination and existing consistency protections but does not reduce history-scan cost.

Each generation request freezes its cutoff before scanning. Overlapping generation requests can observe the same cutoff; no per-user/layout generation lock or transactional database snapshot has been added. Batch timestamps have the existing datetime2(3) precision; tied batches establish the same cutoff. Client-supplied session completion timestamps retain their existing trust and clock semantics.

Validation: `dotnet build TouchTypingTrainerBackendApp.sln --no-restore --verbosity quiet` succeeded with 0 errors and 8 existing test-project warnings on the final incremental build. `dotnet test TouchTypingTrainerBackendApp.sln --no-build --no-restore --verbosity quiet` passed all 690 tests. HTTP and SQL were faked; no real OpenAI requests, database deployment, or database record changes were performed. Real SQL execution and concurrent database behavior remain unverified.
