# Isolated fix validation — 2026-11-13

## Change
Only production source change: ../TouchTypingTrainerDb/Sprocs/adaptive/ReplaceRegularSkillProfile.sql, raw JSON validation at lines 81–88. Integer and float TRY_CONVERT operands are guarded CASE expressions requiring the appropriate rule, JSON numeric type, and DATALENGTH <= 8000. Oversized numeric scalars explicitly fail validation. No truncation, parameter/result changes, or transaction/locking changes.
Other numeric conversions use JSON_VALUE (bounded nvarchar(4000)) after raw validation, or already-typed values; no oversized raw OPENJSON value reaches them.

## Regression runner
Program.cs and RegularProfileDiagnostic.csproj form an explicit opt-in isolated SQL integration/regression runner. It uses production repositories/analyzer/builder/rebuilder, never a web host or generation services.
- --baseline runs original-procedure behavior checks, the existing SQL validation suite, and captures original data/module fingerprints.
- --fixed verifies server/database, deploys source exclusively to hard-coded TypingTutorial_ProfileDiag_20261113, compares behavior, runs the existing SQL suite and lock protection check, then commits a real profile rebuild and validates persistence.
Run from backend repository root. The runner requires the existing isolated database and sessions 13/14. Never change its write target to the original database.
Build: dotnet build tools/RegularProfileDiagnostic/RegularProfileDiagnostic.csproj --no-restore -p:BuildProjectReferences=false
Run: dotnet tools/RegularProfileDiagnostic/bin/Debug/net8.0/RegularProfileDiagnostic.dll --baseline
Then: dotnet tools/RegularProfileDiagnostic/bin/Debug/net8.0/RegularProfileDiagnostic.dll --fixed
OriginalDiagnostic.cs.txt preserves the earlier diagnostic harness. Temporary artifacts are uncommitted; backup/database files must not be committed.

## Results
- Test project build succeeded, zero warnings/errors.
- Regression runner build succeeded, zero errors. NU1900 warning: vulnerability metadata could not be fetched from NuGet; no package restore failure.
- Relevant xUnit tests: 209 passed, zero failed/skipped. Filter: RegularSkillProfile, SkillProfileBuilder, ErrorAnalyzer, SkillProfileSnapshotMapper.
- 29 new SQL regression cases passed for patched procedure; same cases compared against original procedure.
- Existing Validation/ReplaceRegularSkillProfile.sql: all 46 scenarios passed against both original and patched procedures. Covers strict JSON validation, counters/rates, source isolation, stable row identities, stale snapshot rejection, ambient transactions, and rollback after an injected persistence failure.
- Additional competing application-lock test passed (replacement rejected after lock timeout), and stale token rejected after committed rebuild.

Behavior comparison:
- Small and empty valid profiles: succeed before/after.
- Actual large profile and valid large source object: original 8152; patched success.
- Long zero-rate numeric literals of 3999/4000 units: original 8152 (enclosing array exceeds limit); patched success.
- Numeric integer/rate literals at 4001/8001 units, overflowing integers at 3999/4000 units, large wrong-type object/string: original 8152; patched intentional validation error 50000.
- Malformed JSON, wrong root/array types, missing/duplicate/unknown properties, scalar array elements, numeric strings, negative/fractional/overflow counters, float overflow, mismatched rates, invalid sources/layouts: rejected before/after.
- All regression fixture data rolled back, verified by copy table fingerprints before committed rebuild. Identity counters advance during rollback-based tests.

## Deployment/rebuild
Verified server DESKTOP-VTVP54A\LOCALDB#B5BC92D6 and database TypingTutorial_ProfileDiag_20261113 before CREATE OR ALTER. Original TypingTutorial was never a write/deployment target.
Real RebuildAsync(session owner, 1, "1") committed SnapshotId=2115; algorithm version="1"; contributing sessions=2.
Snapshot bytes equal production-serialized expected profile; deserialization/reserialization through AggregatedSkillProfile matches. PersistedAt matches snapshot CreatedAt.
Regular projections: 45 character rows, 282 combination rows, 1 confusion row. Every persisted counter and key compared against expected profile; latency/difficulty reset values verified. Intentional Cyrillic о -> а confusion total=2.

## Safety and remaining work
Original all-table data fingerprints and SQL module fingerprints unchanged across baseline, deployment, regression testing, and rebuild.
Both databases retain sessions 13/14 at 699 events each and UserResults 16/17. Each copied session contains exactly one intentional о -> а event. No adaptive batches in either database. No OpenAI/API/adaptive generation services constructed or called.
Copy changes: updated procedure; one committed snapshot and corresponding regular projections; identity counters advanced from rolled-back fixtures. No other copy data changes from test fixtures.
No application business logic, controller, configuration, migration, or API changes; no commits. Original deployment and endpoint smoke testing require subsequent approval and were not performed. No functional blocker observed in isolated validation.
