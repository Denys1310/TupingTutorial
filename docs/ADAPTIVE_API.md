# Adaptive learning API verification

The API exposes stored adaptive exercises, attempts, and read-only skill statistics.
It does not generate exercises or calculate/update skills.

## Contracts

All nine operations require the existing Identity bearer authentication. The user ID
comes from the authenticated NameIdentifier claim via GetUserId. Creation bodies
reject unknown properties, including UserId, generated Id, and CreatedAt.

| Method | Route | Optional filters |
| --- | --- | --- |
| GET | /api/adaptive-exercises | layoutId |
| GET | /api/adaptive-exercises/{id:int} | none |
| POST | /api/adaptive-exercises | none |
| GET | /api/adaptive-exercises/results | adaptiveExerciseId |
| POST | /api/adaptive-exercises/results | none |
| GET | /api/adaptive-learning/character-skills | layoutId, sourceType |
| GET | /api/adaptive-learning/combination-skills | layoutId, sourceType |
| GET | /api/adaptive-learning/character-confusions | layoutId, sourceType |
| GET | /api/adaptive-learning/profile-snapshots | layoutId |

IDs must be positive. Source types are 1 (Exercise), 2 (Testing), and 3
(AdaptiveExercise). Omitted filters retain the stored procedure's all-values behavior.

Lists return 200 with arrays, including empty arrays. Exercise details and result
creation return 404 for both missing and foreign-owned exercises. Creation returns
201 with an object such as `{"id": 42}` and a Location header. A result's Location
points to its exercise's result history because there is no individual-result GET.

Exercise creation requires a positive existing LayoutId, nonblank StudySet, Strategy
(at most 50 UTF-16 code units), and StrategyVersion (at most 30). The three metadata
fields accept JSON objects or arrays, with no application-specific schema.
Metadata is structured JSON on the wire and raw JSON text at the SQL boundary.
Responses omit the redundant current-user UserId and retain all other entity fields.

Results accept accuracy from 0 through 100 and speed from 0 through 99999999.99.
Both values must be exactly representable with two decimal places; no rounding
is applied. StartedAt and CompletedAt must be nondefault UTC timestamps ending in
Z with millisecond precision, and completion must not precede start.
All response timestamps are marked UTC, following the database's UTC contract.
Speed's business unit remains unspecified by the schema; this API stores the
submitted value without calculating it or assigning a new unit.

Validation errors return 400; missing authentication or user ID returns 401.
Adaptive-only exception handling returns generic problem responses for database
failures without exposing SQL messages. Expected SQL input/integrity errors return
400 and other persistence failures return 500. Internal failures are logged.
The database remains responsible for final ownership and integrity enforcement.

## Manual Swagger sequence

Use a personal development database with the final schema and all nine procedures
already deployed. These steps create exercise and result rows; use no production data.
The API's existing Development configuration enables /swagger.

1. Log in through POST /login?useCookies=false with an existing development account.
   Copy the returned accessToken into Swagger's Authorize dialog under Bearer.
   Paste the token itself; the UI adds the Bearer prefix. Authentication configuration
   is unchanged. The new Swagger definition documents the opaque Identity token.
2. GET /api/adaptive-exercises, optionally with a known layoutId. Expect 200.
3. GET /api/adaptive-exercises/{id} using an ID from that list. Expect 200.
4. POST /api/adaptive-exercises using the body below and an existing layout ID.
   Expect 201, a generated ID, and a Location header.
5. GET the Location returned in step 4. Verify Unicode text and structured metadata.
6. POST /api/adaptive-exercises/results using the second body below, substituting
   the new exercise ID. Expect 201 and a generated result ID.
7. GET /api/adaptive-exercises/results?adaptiveExerciseId={newId}. Verify the attempt.
8. GET /api/adaptive-learning/character-skills?layoutId={layoutId}&sourceType=3.
9. GET /api/adaptive-learning/combination-skills?layoutId={layoutId}&sourceType=3.
10. GET /api/adaptive-learning/character-confusions?layoutId={layoutId}&sourceType=3.
11. GET /api/adaptive-learning/profile-snapshots?layoutId={layoutId}. Verify structured
    ProfileData. Skill data may be empty: completion does not aggregate statistics.
12. Remove authorization and repeat protected requests: expect 401. With another
    development account, verify the first account's exercise is 404, its result
    history is not visible, and submitting a result for that exercise is 404.
13. Verify 400 for layoutId=0, sourceType=4, overlong strategies, scalar metadata,
    malformed JSON, accuracy=100.01, speed=-1, speed=1.001, missing/non-UTC timestamps,
    and completion before start. Verify injected UserId/Id/CreatedAt body properties
    are rejected. Unmatched noninteger exercise paths return 404, not a result lookup.

Exercise creation:

```json
{
  "layoutId": 1,
  "studySet": "ї і є ї і є",
  "strategy": "manual",
  "strategyVersion": "1.0",
  "targetCharacters": ["ї", "і", "є"],
  "targetCombinations": [],
  "generationParameters": {}
}
```

Result creation:

```json
{
  "adaptiveExerciseId": 42,
  "accuracy": 98.75,
  "speed": 250.25,
  "startedAt": "2026-11-06T10:00:00.123Z",
  "completedAt": "2026-11-06T10:01:00.456Z"
}
```

## Automated verification limits

Unit tests cover handler forwarding, ownership prechecks, DTO validation, controller
results, response mapping, and error sanitization. HTTP tests run a loopback Kestrel
host with the real Identity bearer handler, real MVC/MediatR, and mocked repositories.
They use ephemeral data protection and no database or production data.

HTTP tests verify API ownership scoping, not deployed SQL constraints. Live SQL
execution, real-account login, and database migration state require the manual
development verification above. Existing stored procedures, repositories, and
database row mappers are unchanged.
