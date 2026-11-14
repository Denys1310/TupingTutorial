# Temporary regular profile diagnostic — 2026-11-13

No functional fix applied. Do not commit this directory. The backup and database files contain a full development database copy.

## Environment
- Configured API connection: Windows-integrated LocalDB mssqllocaldb, TypingTutorial. Development JSON and user secrets do not override TypingTutorialConnection; no environment variable with that key was present.
- Verified server: DESKTOP-VTVP54A\LOCALDB#B5BC92D6; SQL version 17.0.4025.3; compatibility 170.
- Isolated database: TypingTutorial_ProfileDiag_20261113, restored from COPY_ONLY backup with separate MDF/LDF under this directory. No source data/schema writes.
- Original/copy all-table data fingerprints, SQL module definitions, and column metadata matched before execution. Procedure source matches deployed body; deployment uses CREATE PROCEDURE instead of CREATE OR ALTER and omits GO.

## Execution
Temporary console harness uses production SprocHelper, TypingTelemetryRepository, SkillStatisticsRepository, ErrorAnalyzer, SkillProfileBuilder, RegularSkillProfileRebuilder.
RebuildAsync(session owner, layoutId:1, algorithmVersion:"1") reads snapshots, scans regular telemetry twice, analyzes/builds/validates/serializes the profile, then calls ReplaceRegularSkillProfileAsync with ExpectedSnapshotId=0.
Inputs: @UserId nvarchar(450), @LayoutId int, @AlgorithmVersion nvarchar(30), @ProfileJson nvarchar(max), @ExpectedSnapshotId int. Expected output: SnapshotId int and PersistedAt datetime2(3).
No HTTP endpoint, OpenAI service, adaptive generation, or adaptive persistence invoked.
One initial harness run stopped at a diagnostic user lookup referencing a nonexistent UserId column; corrected to join UserResult.UserFID before rebuilding. That error is unrelated to the application failure.

## Reproduced exception
Top-level SqlException: Number=8152; State=10; Class=16; Procedure=dbo.ReplaceRegularSkillProfile; LineNumber=71; Message=String or binary data would be truncated.
SqlException.Errors contains exactly one entry with those same fields.
Stack: Helpers/SprocHelper.cs:61 -> Repositories/SkillStatisticsRepository.cs:42 -> Services/RegularSkillProfileRebuilder.cs:55.

## Root cause
../TouchTypingTrainerDb/Sprocs/adaptive/ReplaceRegularSkillProfile.sql:71-87 validates OPENJSON values with compound predicates. Lines 81 and 82 call TRY_CONVERT(int/float,p.[value]). Rule/type AND guards do not guarantee short-circuit evaluation.
The real Sources array is 35,644 UTF-16 units (71,288 bytes). Read-only probes against that array raise 8152 for both TRY_CONVERT(int,value) and TRY_CONVERT(float,value). A synthetic nvarchar(max) nonnumeric value of length 4,000 returns NULL; length 4,001 raises 8152.
Thus a valid large JSON array reaches scalar conversion during raw validation, before the transaction, application lock, projections, or snapshot insertion. This is not a repository parameter-size or result-mapping failure.

## Proposed correction — NOT implemented
Make the numeric conversion operands safe regardless of SQL predicate evaluation order: supply only the appropriate numeric scalar through a guarded CASE expression, enforce a suitable length bound, and explicitly reject oversized numeric scalars. Retain strict type, property, counter, rate, and UTF-16 validation. Do not truncate arbitrary JSON then treat it as valid. Apply consistently to integer and rate checks.

## Validation required after approval
- Actual two-session regular rebuild persists a snapshot and expected projections; repository maps SnapshotId/PersistedAt.
- Valid profile arrays over 4,000 units; conversion boundary cases at 4,000/4,001 units; integer and rate paths.
- Oversized numeric scalars, wrong types, duplicate/unknown/missing fields, invalid counters/rates/UTF-16 remain rejected without persistence.
- Existing replacement tests: source isolation, stale snapshot rejection, rollback/ambient transaction behavior, lock behavior, repeat rebuild semantics.
- Recheck telemetry, UserResults, snapshot/projection contents, adaptive row counts, original fingerprints.

## Safety/results
Both completed reproduction runs reported original all-table fingerprints unchanged and no changed copy tables.
Sessions 13 and 14 remain at 699 events each; copy has exactly one intentional Cyrillic о -> а pair in each. UserResults 16 and 17 remain intact (included in whole-table comparisons). Original and copy: snapshots=0, adaptive batches=0, character skills=10, combination skills=6, confusions=4.
Artifacts left: temporary harness/build outputs, create-copy.sql, COPY_ONLY backup, isolated database MDF/LDF, deployed-procedure.sql, this report. SQL backup history was created by the approved backup operation. No application or existing SQL source edits, migrations, fixes, commits, or cleanup/drop operations performed.
