# Implementation Plan: Lesson content delivery

**Branch**: `feature/7-define-lesson-model-sessions-1-14` | **Date**: 2026-12-05 | **Spec**: [spec.md](spec.md)
**Input**: #7 refreshed contract; [#32](https://github.com/k59bee1996/speakflow/issues/32) supplies reviewed content.
**Status**: Approved by user `tôi duyệt` on 2026-12-06 (Asia/Saigon); Hybrid Implement + Validate selected Run. Reviewed #32 content is in `main` through PR #33. Fresh integrated validation, code review and publication remain separate gates.

## Summary

Add a pure directory validator, deterministic content hashing, additive EF schema, atomic SQL Server seed command and authenticated lesson reads. Reuse current Minimal API, EF and MSTest projects with no new dependencies or generic repository layer. Infrastructure and strict CI were implemented before #32. Reviewed content is now integrated. A passing real-content check remains a delivery gate. No product files changed in Plan.

## Technical Context

**Language/Version**: C#/.NET 10; repository EF Core 10.0.14.
**Primary Dependencies**: Existing ASP.NET Core, EF Core SqlServer, System.Text.Json, MSTest 4.5.1 and test-only SQLite; no additions.
**Storage**: SQL Server 2022, existing Identity-backed SpeakflowDbContext; repo JSON source.
**Testing**: Pure rule/hash/substitution tests; existing SQLite API harness; actual disposable SQL Server migration, constraint, transaction and retry checks.
**Target Platform**: Existing Windows development and Linux backend CI/runtime.
**Project Type**: API plus commands in the existing API executable.
**Performance Goals**: Bounded maximum 84 lesson files; one shared catalog projection, one detail lookup plus one user-scoped facts query; no unrequested latency SLO.
**Constraints**: Offline validation before host/DB requirements; validate all input before seed DB access/writes; no authored text invention, no data deletion or Cards API behavior change.
**Scale/Scope**: First delivery 14 lessons; number domain 1–84/stage 1–12. No frontend work.

## Constitution Check

Pre-research and post-design: design conforms to constitution I–V. Business validation/substitution/versioning gets tests; SQL-specific claims need SQL Server evidence. Shared Lessons/Stages omit UserId deliberately; UserFacts has required user FK and user-first unique key. Preserve ProblemDetails/Vietnamese errors, existing cookies, secrets configuration and EF migration ownership. No new project/dependency, no historical snapshots/progress, no automatic shared DB write or publication. Approval gate remains open; conformity is a design assessment, not a human approval or validation result.

Rules read: root `AGENTS.md`, `CLAUDE.md`; `backend/AGENTS.md`, `backend/CLAUDE.md`; `content/lessons/README.md`; `.agents/skills/ticket/SKILL.md`, `ticket-plan/SKILL.md`, `ticket/references/speckit.md`; full native `speckit-specify`, `speckit-plan`, `speckit-tasks` skills; `.specify/memory/constitution.md`. Areas: backend, content/lessons, .github/workflows and feature artifacts. No additional AGENTS.md exists in planned backend/content/CI subpaths. Research performed inline within assigned Plan worker; no further delegation.

## Project Structure

### Documentation (this feature)

`specs/7-lesson-content/{spec,plan,tasks,research,data-model,quickstart}.md`, `contracts/content-and-api.md`, `checklists/requirements.md`. `.work/7/01-plan.md` only links these and records identities/gates.

### Source Code (repository root)

```text
backend/src/Speakflow.Api/
  Program.cs                         # early content-command dispatch; lesson route registration
  Content/ContentCommand.cs          # args, diagnostics, offline validator/seed boundary
  Content/LessonContentValidator.cs  # parse/schema/cross-file/token validation
  Content/CanonicalContentJson.cs    # deterministic normalized document + SHA-256
  Content/ContentSeeder.cs           # retry-compatible atomic upsert
  Features/LessonEndpoints.cs        # authenticated catalog/detail
  Features/LessonPersonalizer.cs     # literal one-pass string-value substitution
backend/src/Speakflow.Data/
  Entities/{Stage,Lesson,UserFact}.cs
  Entities/Card.cs                   # additive fields, excluded from existing card JSON
  SpeakflowDbContext.cs
  Migrations/*_LessonContent*        # generated migration/designer + snapshot only
backend/tests/Speakflow.Tests/
  LessonContentFixtures.cs           # synthetic, test-only files generated in temp directories
  ContentValidationTests.cs
  ContentCommandTests.cs
  ContentHashTests.cs
  ContentSeederTests.cs
  LessonEndpointTests.cs
  LessonPersonalizerTests.cs
  LessonSqlServerTests.cs
  ApiFactory.cs                     # new SQL collation/fixed-char test adaptation if needed
  SpeakflowDbContextModelTests.cs
  CardAndNoteTests.cs                # card wire/reset regression assertions
backend/README.md
content/lessons/README.md
content/lessons/L001.json ... L014.json, stages.json  # supplied/reviewed through #32
.github/workflows/backend-ci.yml
```

**Structure Decision**: Small cohesive content services in the API (uses existing Data project); no third project, abstraction hierarchy or parallel workflow engine. New card fields use property-level JsonIgnore so endpoints that currently serialize Card entities retain their exact old snake_case response shape; no card endpoint/front/provenance mapping changes.

## Design and sequence

1. US1: validate directory and schema as a pure operation; closed known-field shape, duplicate-property rejection, text/keyword typing and exact token grammar are approval proposals in [data-model.md](data-model.md). ContentCommand dispatches `validate-content` before `WebApplication.CreateBuilder`, connection-string guard, DI/auth/health setup or app.Build. Parse optional content-root strictly; use `Path.GetFullPath` against current working directory, default `content/lessons`. No appsettings/DB secrets needed.
2. US2: add migration/model; retain Front/SeedKey, existing indexes/history and reset behavior. `seed-content` validates using the same pure path first, then builds/resolves normal configured DB services, rejects pending migrations, and invokes seeder. Never auto-migrate. Serializable transaction runs inside CreateExecutionStrategy.ExecuteAsync; each attempt uses a new scope/context and reloads rows. Upsert stages/lessons by unique number, compare hash, save changed rows only, no deletes. Keep immutable validated input and baseline desired result outside retry delegate; verify target hashes/stage values after an uncertain commit and reuse planned summary counts when already committed rather than incrementing versions twice. Fail nonzero if outcome cannot be established; do not announce rollback after an unknowable commit outcome. See research and tests.
3. US3: explicitly require existing auth on `/api/v1/lessons` group, preserve HTTPS/no-store middleware. Project catalog as shared number/stage/title/kind without querying personal facts. Detail parses stored ContentJson into a fresh JSON tree, queries only facts with current UserId, replaces exact tokens in string values once, and returns JSON directly to preserve camelCase file fields despite global SnakeCaseLower. No keys or persisted entities mutate. Use ApiData.Missing for absent number including 99.
4. US4 (continuation authorized 2026-12-06): implement full-directory offline validation on every push/PR now, independently of #32 completion. Keep the real content/lessons directory as its unconditional input; empty/invalid content fails, with no fixtures, allow-empty switches, conditional absence skips or continue-on-error. Run the complete .NET test suite against a dedicated disposable SQL Server instance in CI (runtime-generated credentials, bounded readiness, verified cleanup), preserving portable and SQL coverage. Keep the supplied L001/stage draft only as explicitly labelled reference test fixtures outside production content and verify its compatibility. PR #33 integrated the reviewed L001–L014 and stage metadata. Fresh real-content CI and the 14-lesson catalog checks apply to the integrated checkout. This resequences CI implementation without reducing any acceptance criterion.

## Acceptance mapping

| Issue #7 criterion (ordered as issue) | Story | Task IDs / evidence |
| --- | --- | --- |
| Empty/populated SQL migration, retained cards/reviews/API | US2 | T011, T015, T016, T024, T029; actual SQL + wire regression |
| Root seed command/counts | US2 | T012–T014, T028 |
| Repeat seed no updates/versions/duplicates | US2 | T012–T015 |
| One sentence version vs formatting/property order | US2 | T009, T010, T012–T015 |
| Invalid file/unknown token and DB failure atomicity | US1/US2 | T003–T008, T012, T015 |
| Real 14 lessons/metadata, ordered catalog | US3/US4 | T017, T019, T025, T027, T028; fresh integrated validation and review pending |
| Own/missing facts, storage untouched/isolation | US3 | T017–T021, T031 |
| 99 missing/anonymous rejected | US3 | T017, T019 |
| Full rule/review/cross-file/hash/seed/isolation tests | US1–US3 | T003, T004, T009, T012, T015, T017, T018, T024 |
| CI real-content failures + build/test | US4 | T026, T027, T029, T032 |

## Approval decisions and limitations

Approved design decisions: strict unknown/duplicate-property handling, required-text/keywords types, indexed-key sizes/collation; canonical hash normalization; retry/uncertain-commit handling and serializable batch; JsonIgnore to preserve Card wire shape; UserFacts retained on learning reset (writes/reset semantics deferred to #13); phased #32-dependent final CI/content acceptance. The 2026-12-06 plan approval covers these decisions. Refer to data model/contracts for exact definitions.

The planning base was `8bc44d4b34702d889518cdb54c7540f208ddb044`. The ticket worktree now includes the PR #33 merge at `699fc1d48ad23786cecb0993140b7d0b1404efb1`. Use the integrated checkout for fresh build, test and disposable SQL evidence. Original estimate 10h should be re-estimated after approval: schema/validator/CLI/read work plus SQL verification is broader than a content copy; content authorship schedule belongs to #32.
