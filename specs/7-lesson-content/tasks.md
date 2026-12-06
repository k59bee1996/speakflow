# Tasks: Lesson content delivery

**Input**: [plan.md](plan.md), [spec.md](spec.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/content-and-api.md](contracts/content-and-api.md), [quickstart.md](quickstart.md).
**Authorization**: User approved the plan on 2026-12-06 with `tôi duyệt`; Hybrid Implement=Run, Validate=Run. PR #33 integrated the reviewed #32 content. Tests are required by #7 and the constitution. Publication requires separate approval.
**Format**: `- [ ] Tnnn [P?] [USn?] Description with path`. [P] means distinct files with no dependency on an unfinished task in that parallel group; it does not authorize subdelegation.

## Phase 1: Setup

- [X] T001 Verify approved plan/gate and recorded branch/base/source against `.work/7/00-context.md`, `.work/7/checkpoint.md` and `specs/7-lesson-content/plan.md`; read applicable root/backend/content rules and run guarded native prerequisites before implementation. Stop on conflicting pointers or unapproved scope; no new dependencies.

## Phase 2: Foundational

- [X] T002 Create `backend/tests/Speakflow.Tests/LessonContentFixtures.cs` with synthetic valid normal/review/stage builders and isolated temporary-directory cleanup; provide mutation helpers for every documented field/rule without creating product lesson files.

## Phase 3: US1 - Check content before loading (P1, MVP)

**Goal**: Offline complete-directory checking with actionable diagnostics.
**Independent test**: Valid synthetic set succeeds without DB config; every invalid category fails with filename/path and no DB access.

- [X] T003 [P] [US1] Add parameterized `backend/tests/Speakflow.Tests/ContentValidationTests.cs` cases for every required field/type/enum/range/count, missing/duplicate/unknown properties, empty/missing/unreadable directory, unexpected root/nested JSON/filename mismatch, stage/card/lesson duplicates, review forms/references and all recursive token failure forms; include valid boundary cases.
- [X] T004 [P] [US1] Add `backend/tests/Speakflow.Tests/ContentCommandTests.cs` contract tests for option parsing/counts/exit codes/diagnostics and a subprocess invocation without connection configuration/user-secrets proving executable validator dispatch precedes host/DB setup; cover explicit path from another working directory.
- [X] T005 [US1] Implement directory parsing/diagnostic batch and metadata/lesson scalar rules in `backend/src/Speakflow.Api/Content/LessonContentValidator.cs`, implementing [data-model.md](data-model.md) `ContentSet.files`, `StageDocument.number`, `StageDocument.title`, `StageDocument.goal`, `LessonDocument.number`, `LessonDocument.stage`, `LessonDocument.title`, `LessonDocument.goal`, `LessonDocument.kind`, `LessonDocument.talkType`; preserve source text and detect duplicate properties before DOM lookup loses them.
- [X] T006 [US1] Add nested object/collection rules in `backend/src/Speakflow.Api/Content/LessonContentValidator.cs`, implementing [data-model.md](data-model.md) `LessonDocument.shadowing`, `LessonDocument.cards`, `LessonDocument.talk`, `LessonDocument.qa`, `LessonDocument.journal` including every named child-field type; do not infer stage titles or teaching content.
- [X] T007 [US1] Complete cross-file stage/review/uniqueness checks and recursive token scanner in `backend/src/Speakflow.Api/Content/LessonContentValidator.cs`, implementing [data-model.md](data-model.md) `LessonDocument.stage`, `LessonDocument.cards`, `LessonDocument.talk`, `LessonDocument.tokens`; emit deterministic file/path errors and immutable validated batch.
- [X] T008 [US1] Implement validate-content branch/args/output in `backend/src/Speakflow.Api/Content/ContentCommand.cs` and early dispatch in `backend/src/Speakflow.Api/Program.cs` per `specs/7-lesson-content/contracts/content-and-api.md`; preserve existing server/account commands and run T003/T004 tests.

## Phase 4: US2 - Load content safely and repeatably (P1)

**Goal**: Additive schema and retry-compatible atomic upsert without Card/history regressions.
**Independent test**: On migrated disposable SQL, seed/reseed/edit/fail and compare stored rows, versions, summary and retained learning data.

- [X] T009 [P] [US2] Add `backend/tests/Speakflow.Tests/ContentHashTests.cs` for property-order/whitespace/escaped-equivalent strings/integer-equivalent numeric formatting, text and array-order significance, recursive nesting and unchanged input objects.
- [X] T010 [US2] Implement `backend/src/Speakflow.Api/Content/CanonicalContentJson.cs` using `specs/7-lesson-content/research.md` hash algorithm and [data-model.md](data-model.md) `Lesson.ContentJson`, `Lesson.ContentHash`; integrate validated normalized batch with `backend/src/Speakflow.Api/Content/LessonContentValidator.cs` and run hash tests.
- [X] T011 [US2] Add entities `backend/src/Speakflow.Data/Entities/Stage.cs`, `Lesson.cs`, `UserFact.cs`, additive `Card.cs` fields with JsonIgnore, and mappings in `backend/src/Speakflow.Data/SpeakflowDbContext.cs`; generate EF `backend/src/Speakflow.Data/Migrations/*_LessonContent.cs`, designer and snapshot only. Implement [data-model.md](data-model.md) `Stage.Number`, `Stage.Title`, `Stage.Goal`, `Lesson.Id`, `Lesson.Number`, `Lesson.StageNumber`, `Lesson.Title`, `Lesson.Kind`, `Lesson.TalkType`, `Lesson.ContentJson`, `Lesson.ContentHash`, `Lesson.ContentVersion`, `UserFact.UserId`, `UserFact.Key`, `UserFact.Value`, `Card.FrontEn`, `Card.FrontVi`, `Card.SourceType`, `Card.SourceKey`, `Card.LessonId` with all documented keys/FKs/checks/filters/collations. Preserve old rows/defaults/Front/SeedKey/indexes. Adapt new SQL-specific collations/char types only in `backend/tests/Speakflow.Tests/ApiFactory.cs` and extend `SpeakflowDbContextModelTests.cs` for required facts ownership/shared exceptions and generated model/migration metadata.
- [X] T012 [US2] Add `backend/tests/Speakflow.Tests/ContentSeederTests.cs` for first/repeat/one-change/hash-format/stage-only/absent-source behavior, summary totals, zero DML for unchanged rows, invalid-input no-write and mid-batch write-failure rollback. Add controlled execution-strategy retry and commit-uncertainty cases with fresh state and no duplicate version advance; test fixtures must not require #32.
- [X] T013 [US2] Implement `backend/src/Speakflow.Api/Content/ContentSeeder.cs`: immutable validated batch, natural-key upsert, hash/version transitions from [data-model.md](data-model.md) `Lesson.Number`, `Lesson.ContentJson`, `Lesson.ContentHash`, `Lesson.ContentVersion`, stage comparisons, serializable transaction inside execution strategy and fresh context per attempt. Preserve planned summary across verified uncertain commit, detect unexpected baseline/desired-state divergence rather than overwrite stale state, save changed rows only, no deletes.
- [X] T014 [US2] Add seed-content branch in `backend/src/Speakflow.Api/Content/ContentCommand.cs` and `backend/src/Speakflow.Api/Program.cs`: validate before host/DB, require configured already-migrated schema without automatic migrations, invoke seeder and print committed/verified summary or safe nonzero error. Extend `backend/tests/Speakflow.Tests/ContentCommandTests.cs` for invalid seed no DB access, missing config/pending schema and counts; run portable seed tests.
- [X] T015 [US2] Add `backend/tests/Speakflow.Tests/LessonSqlServerTests.cs` with SqlServer category and required explicitly disposable target from `SPEAKFLOW_TEST_SQL_CONNECTION`; selected category without setup fails. Exercise empty and old-schema migration upgrade, retained cards/soft-deleted cards/reviews/SeedKey, actual new ranges/enums/JSON/version/FKs/filtered uniqueness/collation, unchanged zero DML, database mid-batch rollback and retry-enabled seeding. Separate simulated transient/commit faults from actual SQL engine evidence; follow `specs/7-lesson-content/quickstart.md` target guards.
- [X] T016 [US2] Extend `backend/tests/Speakflow.Tests/CardAndNoteTests.cs` to assert exact prior Card JSON fields on list/detail/queue/create/grade, retained reviews, unchanged Front/SeedKey and learning reset behavior (including retained facts); run existing Card/note/review regression suite after additive model migration.

## Phase 5: US3 - Read personalized lessons (P2)

**Goal**: Authenticated catalog/detail with current-user facts and source-shaped content.
**Independent test**: Two sessions with different facts, missing facts, hostile literal fact values and absent lesson 99; saved JSON stays identical.

- [X] T017 [P] [US3] Add `backend/tests/Speakflow.Tests/LessonEndpointTests.cs` for exact shared catalog fields/order without fact query/substitution, no progress filter, source camelCase detail/review forms, own/missing/other-user facts, unchanged stored JSON, anonymous/revoked-session 401, HTTPS errors and 99 404 ProblemDetails.
- [X] T018 [P] [US3] Add `backend/tests/Speakflow.Tests/LessonPersonalizerTests.cs` for every allowed token across nested strings, repeated tokens, unknown/missing fact handling, literal fact values containing tokens/quotes/markup, keys untouched and no input mutation.
- [X] T019 [US3] Implement `backend/src/Speakflow.Api/Features/LessonEndpoints.cs` per `specs/7-lesson-content/contracts/content-and-api.md`: shared no-tracking ordered projections/detail lookup, user-filtered allowed-key facts only, source-shaped direct JSON result and ApiData.Missing; no fact writes, locking or progress.
- [X] T020 [US3] Implement `backend/src/Speakflow.Api/Features/LessonPersonalizer.cs` using [data-model.md](data-model.md) `LessonDocument.tokens`, `UserFact.UserId`, `UserFact.Key`, `UserFact.Value`: ordinal single-pass string-value substitution into fresh JSON copies; keep catalog titles as the shared stored projection and run T018 tests.
- [X] T021 [US3] Register lesson routes/services with explicit authenticated group in `backend/src/Speakflow.Api/Program.cs` retaining existing middleware/global JSON policy; run `backend/tests/Speakflow.Tests/LessonEndpointTests.cs` and auth/Card regressions.

## Phase 6: US4 - Deliver approved first fourteen lessons (P2)

**Goal**: Real reviewed content plus fail-on-invalid/empty CI.
**Independent test**: Full committed directory validates, initial delivery seeds catalog 1–14, and invalid/empty inputs fail the same CI command.

- [X] T022 [US4] Update `content/lessons/README.md` and `backend/README.md` with approved schema/metadata/review/token rules, CLI path/exit/count/version behavior, early offline validation, migration requirements, API casing/auth/error contract, Card/reset compatibility and #32 dependency. Do not imply content already supplied or historical sessions implemented.
- [x] T023 [US4] Run restore, Release build and nonzero portable tests for `backend/Speakflow.sln` using `specs/7-lesson-content/quickstart.md`; record exact source, counts, failures/skips and raw output in `.work/7/03-validation.md` only during selected Validate stage. Fixture-backed infrastructure success cannot yield final acceptance while #32 remains pending.
- [x] T024 [US4] Provision/verify only explicitly disposable SQL targets and execute nonzero `SqlServer` category from `backend/tests/Speakflow.Tests/LessonSqlServerTests.cs` for empty/upgrade/constraint/seed/rollback/retry scenarios; record target provenance and actual results in `.work/7/03-validation.md`. Missing SQL setup/evidence is a failed required check, not a skip-based PASS.
- [X] T025 [US4] Integrate supplied reviewed `content/lessons/L001.json`–`L014.json` and `content/lessons/stages.json`; verify author/source/reviewer evidence from #32 without self-approving content or inventing stage titles/text. Resolve content feedback with the content owner; do not weaken validator to fit bad input.
- [X] T026 [US4] Implement now, independently of T025, per the user's 2026-12-06 continuation: extend `.github/workflows/backend-ci.yml` with unconditional offline validation of the complete real `content/lessons` directory on push/pull_request without database secrets. Retain restore/build and full portable/SQL test coverage using a uniquely owned disposable SQL runner (or equivalently strict setup), runtime-generated credentials and always cleanup. Empty/invalid production content must fail; never add allow-empty, draft/fixture fallback, conditional-absence or continue-on-error workarounds. Successful real-content delivery still depends on T025/T027/T028.
- [X] T027 [US4] After T025/T026, execute positive real-content validation for the exact `.github/workflows/backend-ci.yml` command; record 14 real lesson count and successful exit in `.work/7/03-validation.md`.
- [X] T028 [US4] After #32 integration, use disposable migrated delivery DB to run root seed twice, assert 14 ordered lessons/numbers 1–14, personalized lesson 1/missing fact/99/anonymous flows and existing Card smoke; record results in `.work/7/03-validation.md` per `specs/7-lesson-content/quickstart.md` without modifying shared DB or adding fact-write API.

## Phase 7: Polish & cross-cutting gates

- [X] T029 Reconcile all #7 acceptance evidence with `specs/7-lesson-content/spec.md`, `plan.md`, `tasks.md`, run native Converge after approved Implement and required Validate/full-diff Review in selected stages, inspect complete diff for secrets/scope and update `.work/7/checkpoint.md`; rerun required checks after fixes. No final PASS, merge-ready PR, commit/push or publication authority is implied by these tasks; remaining #32/SQL/human gates stay explicit.

## Dependencies & execution order

T001 -> T002 -> US1 (T003–T008) -> US2 (T009–T016) -> US3 (T017–T021). Within a story, test definitions precede associated implementation and are run after code is present. T009 can start after foundation; T011 is shared schema for US2/US3. T019/T020 can proceed after their tests and schema; T021 depends on both. US4 T022–T024 can proceed with fixtures after infrastructure. T026 implements strict CI independently, T031 covers the draft reference, and T032 verifies CI locally. PR #33 satisfies T025. T027/T028 verify the integrated checkout and T029 is final cross-story reconciliation. Tests/build/SQL actions run only when corresponding workflow stage is authorized; an unchecked task is not permission.

Independent story testing does not mean no shared prerequisites: US1 needs no DB; US2 uses valid fixture sets; US3 can seed fixtures directly rather than depend on final #32 content; US4 is the final real delivery.

## Parallel examples

- US1: T003 validation tests and T004 command tests touch different files after T002.
- US2: T009 hash tests can be prepared while T011 schema work is planned; T010 must await its tests and precede hash-dependent seeding. T012/T015 both consume the seeder contract, but execution waits for seeder/schema.
- US3: T017 endpoint tests and T018 substitution tests are independent files; T019 and T020 implementations then converge at T021.
- US4: external #32 authorship proceeds separately while backend work continues; T026/T031/T032 can proceed independently of final content. T027 and T028 can run in parallel after the reviewed content is integrated. No agent spawning is prescribed.

## Implementation strategy

MVP is US1 offline validation with test-only fixtures. Continue to schema/atomic seed, then authenticated reads while #32 authors content independently. This is an infrastructure checkpoint, not a merge-ready subset or reduced issue acceptance. Enable strict real-directory CI now. Integrate reviewed content before final validation, review and publication gates. No required test is optional and no product lesson is fabricated.

Task count: 32 total. All T001-T032 are complete for implementation and the fresh integrated validation/full-diff review. Commit, push and PR creation still require separate fresh publication approval; hosted CI, human review and merge remain later gates.


## Phase 8: Convergence

- [X] T030 Use ordinal comparison for EF tracking of case-distinct `UserFact.Key` values and verify case-only `Card.SourceKey` changes using the SQL Server model per T011/T015 and [data-model.md](data-model.md) (partial).

## Phase 9: Convergence

- [X] T031 Verify the exact #32 draft L001 and proposed stages as provenance-labelled test fixtures using the offline CLI, authenticated talk-context substitution, content hashing and the actual seed executable against an isolated SQL Server per resumed #7 US1–US4 (partial).
- [X] T032 Verify the independent CI jobs via workflow lint, the full unfiltered suite using the Bash SQL Server runner, verified container cleanup, and the strict validator command on valid reference, empty and invalid inputs per T026 and FR-013 (partial).
