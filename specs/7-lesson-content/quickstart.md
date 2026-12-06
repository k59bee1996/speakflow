# Quickstart validation guide

Run these checks against the integrated repository, which contains the approved #32 content from PR #33. Keep all local/shared DB credentials out of artifacts.

## Prerequisites

.NET 10 SDK; existing EF tool restored from backend/dotnet-tools.json. For SQL checks, use the isolated CI runner below or provision an explicitly disposable local SQL Server 2022 target with runtime-generated credentials. Never reuse a shared/production database. Docker daemon reachability alone proves no schema or target readiness.

## Portable checks (repository root)

```text
dotnet restore backend/Speakflow.sln
dotnet build backend/Speakflow.sln --configuration Release --no-restore
dotnet test backend/Speakflow.sln --configuration Release --no-build --filter "TestCategory!=SqlServer"
dotnet run --project backend/src/Speakflow.Api --configuration Release --no-build --no-launch-profile -- validate-content --content-root content/lessons
```

Validator must work with no ConnectionStrings__Speakflow/user-secrets configured. Tests must launch the executable/subprocess in an environment without DB config to prove early dispatch (an injected validator unit test alone is insufficient). Synthetic fixtures are generated in test-owned temporary directories and deleted afterward. The draft L001 and proposed stages from #32 are checked in exclusively as reference fixtures under backend/tests. Real repository input from PR #33 must succeed with 14 lessons. Mutating one temporary file and emptying a temporary directory must fail with diagnostics; never damage committed content to test failure.

## Actual SQL Server checks

SqlServer tests accept `SPEAKFLOW_TEST_SQL_CONNECTION`, pointing only to a dedicated disposable test database; selecting category without it fails setup. The harness verifies an explicit disposable name/prefix before creating/cleaning only test-owned databases. Execute:

```text
dotnet test backend/Speakflow.sln --configuration Release --no-build --filter "TestCategory=SqlServer"
```

Run and record nonzero SQL test counts. Harness scenarios: migrate empty database to latest; separately migrate another empty target to `20261103153820_RollingLoginFailureWindow`, insert representative users/cards/soft-deleted cards/reviews/SeedKey values, then migrate latest and compare all retained values/FKs. Exercise actual new FK/range/enum/JSON/version constraints, multiple NULL SourceKeys, same-user duplicate non-null rejection and cross-user acceptance. Verify production collation/key sizes and no pending model changes. SQLite/script generation cannot replace these checks.

Seed scenarios on these disposable migrated targets: first load; repeat with a write interceptor proving zero DML on unchanged rows; one text edit; property-order/format/escaped-equivalent strings; array reorder; stage-only edit; absent source file; one invalid file; DB failure after some stage/lesson writes. Assert hashes, versions/counts and complete rollback. With SQL retry enabled, inject a controlled transient failure and commit-uncertainty simulation, verify fresh attempt state and no duplicate/version advance; record simulated fault boundaries separately from actual engine behavior. No full Validate PASS if SQL checks are missing/skipped.

For a manual local smoke after provisioning and applying migrations per backend/README.md, set normal API connection via user-secrets/environment and run root `seed-content` command from the contract twice. Start HTTPS API, authenticate using existing account/session flow, check catalog and lesson 1/99 anonymously and with two users. Seed test facts directly only in this disposable DB (no new fact-write API). Verify personal token values, unchanged stored JSON and existing Card create/read/queue/grade/delete/reset contracts.

## CI and final delivery

The independent content job runs the repository-root validator above on every push and pull request. It validates the reviewed repository content and rejects empty or invalid input. Use temporary directories for failure checks.

The backend build/test job runs the full suite, including SqlServer cases, with the Bash runner below after the Release build. It uses Docker and OpenSSL to provision an isolated SQL Server 2022 container, generates credentials at runtime and verifies cleanup.

```bash
bash backend/scripts/test-with-sql-server.sh
```

Check all integrated L001–L014 plus referenced stages, seed an empty disposable delivery database twice from the repository root with `dotnet run --project backend/src/Speakflow.Api -- seed-content`, and assert catalog numbers exactly 1–14. Verify the existing independent CI validator succeeds on the reviewed corpus without database secrets. Temporary invalid/empty inputs must demonstrate nonzero failure. Record exact source SHA/diff, restore/build/test exit codes, nonzero portable/SQL counts, content counts, failures/skips, SQL target provenance and raw checks in .work/7/03-validation.md. Final acceptance requires the integrated content results and actual SQL proof.
