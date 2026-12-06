# Tasks: Approved lesson content 1–14

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [quickstart.md](quickstart.md)
**Organization**: One exact-package import, then content validation/review and gated delivery. Checkbox completion requires actual evidence; pending publication/integration tasks are not local implementation defects.

## Phase 1: Setup

- [x] T001 Verify author/source outline and Hoàng's exact-package approval in `.work/32/00-context.md` and `.work/32/approval-comment.json`; preserve archive hash and all seven original criteria in `specs/32-approved-lesson-content/spec.md`.
- [x] T002 Verify branch/base/worktree, existing content inventory and #7 read-only identity/status/257-path baseline in `.work/32/ticket-7-readonly-baseline.json`; record implementation starting state in `.work/32/02-implementation.md`.

## Phase 2: Foundational prerequisite

- [x] T003 Verify `H:/My-Projects/SpeakFlow-ticket-32-content.zip` checksum and exact safe 15-entry inventory against `.work/32/approved-package-manifest.json`; reject duplicates, absolute/traversal/unexpected paths or links before any content extraction.

## Phase 3: User Story 1 - Receive approved material (P1 / MVP)

**Independent test**: All 15 actual destination files equal the approved ZIP bytes and pass complete-set content checks. Existing models/rules are reused; no new unit-test suite or runtime code is required.

- [x] T004 [US1] Extract only approved bytes into `content/lessons/L001.json` through `content/lessons/L014.json` and `content/lessons/stages.json`, without rewriting JSON or unrelated files; add `content/lessons/.gitattributes` with individual `-text` rules for exactly these 15 filenames; record exact paths and native convergence result in `.work/32/02-implementation.md`.
- [X] T005 [US1] Independently compare all 15 delivered raw files against ZIP bytes, manifest size/SHA-256 and raw-versus-filtered Git blob hashes; verify exact-filename attributes and checkout byte preservation with temporary object/index storage under `.work/32/`, without touching real staging/shared config; record per-file results in `.work/32/03-validation.md` with supporting ignored evidence.
- [X] T006 [US1] Inspect complete JSON inventory, lesson/stage identities, section totals, review/talk type placement, card keys, allowed placeholders and references under `content/lessons/`; record raw counts/results in `.work/32/03-validation.md`.
- [X] T007 [US1] Run the exact existing Release DLL `validate-content` invocation in `specs/32-approved-lesson-content/quickstart.md` from #32 against actual `content/lessons`; record command, output and exit code in `.work/32/03-validation.md`, explicitly distinguishing remaining original AC6 exact-command integration evidence.

## Phase 4: User Story 2 - Review and integrate honest delivery (P2)

**Independent test**: Evidence traces approval to the delivered package and records local technical results, focused publication proposal and all remaining delivery/integration gates. Final catalog acceptance requires separate coordinated execution.

- [X] T008 [US2] Verify #7 identity/status and all 257 baseline path hashes remain unchanged against `.work/32/ticket-7-readonly-baseline.json`; check the whole proposed file set for scope/secrets/whitespace and record commands/counts/source state in `.work/32/03-validation.md`.
- [X] T009 [US2] Review the complete tracked and untracked ticket diff against all seven criteria and approved package; record findings/fixes and revalidation in `.work/32/04-review.md`, with no unresolved critical/major findings.
- [X] T010 [US2] Write ignored `.work/32/07-integration-handoff.md` with exact hash/files, actual local command/results, read-only #7 supporting evidence and remaining exact-command/seed/authenticated 14-item catalog steps; make no #7 or GitHub writes.
- [X] T011 [US2] Prepare `.work/32/05-pr.md` with exact reviewed paths, commit message, draft PR title/body to `main`, `Closes #32`, validation and explicit do-not-merge-until-catalog-evidence condition; hard-stop before publication for the parent's fresh exact-batch approval.
- [ ] T012 [US2] AFTER fresh publication approval only, parent explicitly stages reviewed `content/lessons/` files and `specs/32-approved-lesson-content/` documents, inspects staged diff, commits/pushes/creates the focused draft PR and records actual evidence in `.work/32/05-pr.md` (AC2; pending beyond proposal).
- [ ] T013 [US2] AFTER coordinated #7 integration only, integration owner runs the original exact `dotnet run --project backend/src/Speakflow.Api -- validate-content --content-root content/lessons` on the complete real integrated set and records actual exit/output in `.work/32/07-integration-handoff.md` (AC6; deferred, no #7 execution in this run).
- [ ] T014 [US2] AFTER authorized coordinated seeding only, integration owner verifies the authenticated catalog returns exactly 14 approved lessons and records actual evidence in `.work/32/07-integration-handoff.md`; reconcile full #32/#7 criteria before merge/closure (AC7; deferred).

## Phase 5: Polish and continuity

- [X] T015 Update `.work/32/checkpoint.md` after each stage with exact native paths, source state/evidence freshness, local outcomes, deferred tasks and remaining approval gates; keep `.work/32/01-plan.md` a link/authority record only.

## Dependencies and Execution Order

`T001 → T002 → T003 → T004 → T005/T006 → T007 → T008 → T009 → T010 → T011 → [fresh approval] T012 → [coordinated integration] T013 → [authorized seed/catalog evidence] T014`.

T015 runs at each stage boundary. Implement owns T001–T004 and its convergence/implementation evidence; Validate owns T005–T008; Review owns T009; parent prepares/accepts T010–T011 and owns publication T012. T013–T014 remain deferred integration gates, not requirements to mutate #7 now. Check only the work actually performed.

## Parallel Opportunities

After T004, US1's byte comparison and JSON inventory can be independent read-only checks with separate ignored evidence files. US2's approval-reference inspection can run independently of content checks; final review/proposal still depends on current validation. The single byte extraction and source-changing operations remain sequential. No worker may write #7.

## Implementation Strategy

Deliver US1 as the smallest complete approved content increment, then validate and review the whole proposed diff before US2's publication proposal. Use existing dependencies only. Do not split or rewrite the approved package, add runtime architecture, claim future task completion, or treat historical #7 SQL probes as new #32 SQL/API evidence. Local proposed-diff validation may pass while T012–T014 remain openly pending.
