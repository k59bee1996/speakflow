# Implementation Plan: Approved lesson content 1–14

**Branch**: `feature/32-approved-lesson-content` | **Date**: 2026-12-06 | **Spec**: [spec.md](spec.md)
**Base**: `origin/main` at `8bc44d4b34702d889518cdb54c7540f208ddb044`

## Summary

Import the exact 15 approved ZIP entries as bytes into `content/lessons/`, preserve their checkout bytes with one narrowly scoped attributes file, validate the real directory using existing tools, review the complete proposed diff and prepare a focused draft PR proposal. Preserve approved content, #7's active workspace and every original acceptance gate. No runtime implementation is needed.

## Technical Context

- **Format/storage**: Existing UTF-8 JSON lesson files and stage metadata; no new persistence model.
- **Dependencies**: Existing Python standard library, Git, .NET runtime and #7's already-built Release validator. No package installation, restore or build.
- **Testing**: Archive/inventory integrity, independent per-file byte/SHA-256 and filtered Git-blob identity checks, JSON counts/references, real content CLI, scope/secrets/whitespace review and unchanged #7 baseline.
- **Platform/scope**: Existing Windows worktree; 14 lessons, two stages, 15 approved JSON files, one exact-filename `.gitattributes` preservation file plus required native SDD documents. No new performance behavior or targets.
- **Constraints**: Exact archive SHA-256 in the specification; approved JSON must not be edited or reserialized. No backend, CI, frontend, #7 or shared database writes. No publication before fresh approval.

## Constitution Check

Pre-research and post-design checks pass for this bounded plan: approved scope is unchanged, existing boundaries are respected, no dependencies or runtime behavior are added, native SDD has one feature directory, and reviewer/publication/integration gates are preserved. Backend and frontend build/test requirements do not apply because their code/configuration is unchanged. Content checks below remain mandatory.

Rules read: root `AGENTS.md`, `CLAUDE.md`, `content/lessons/README.md`, `.specify/memory/constitution.md`, ticket/ticket-plan skills, ticket Spec Kit mapping and installed native Specify/Plan/Tasks skills. #7's clarified content README and existing validation evidence were consulted read-only. Backend/frontend area rules are not applicable because neither area will be changed.

## Project Structure

```text
content/lessons/L001.json … L014.json   # exact approved archive bytes
content/lessons/stages.json            # exact approved archive bytes
content/lessons/.gitattributes         # -text for exactly the 15 approved filenames
specs/32-approved-lesson-content/
  spec.md, plan.md, tasks.md
  research.md, quickstart.md
  checklists/requirements.md
.work/32/                             # ignored evidence and integration handoff
```

**Structure decision**: Use the existing content contract. No new data model, interface contract or architecture is introduced, so separate `data-model.md` and `contracts/` would duplicate existing rules and are omitted. [research.md](research.md) records resolved execution choices; [quickstart.md](quickstart.md) defines validation and integration boundaries.

## Delivery and Validation

1. Verify archive checksum and exact 15-entry allowlist, rejecting duplicates, traversal, absolute paths, unexpected entries and links before extraction. Extract only `content/lessons/L001.json` through `L014.json` and `stages.json` as bytes without overwrite of unrelated files.
2. Add `content/lessons/.gitattributes` with exactly 15 individual filename rules (`L001.json -text` through `L014.json -text`, and `stages.json -text`). This preserves approved LF bytes through Windows checkout despite `core.autocrlf=true`; do not broaden patterns or change shared Git configuration. Independently reopen the ZIP and compare every destination file's raw bytes, size and SHA-256 against its archive member and intake manifest. Compare raw versus Git-filtered blob identity and verify checkout preserves the approved bytes using temporary object/index storage under `.work/32/`, never the real staging index.
3. Inspect the complete JSON inventory: filename/number mapping, stages 1–2, normal/review placement, talk types and section counts, card keys, permitted placeholders and valid references. Record raw per-file/count results; the real CLI is authoritative for #7's schema.
4. From the #32 worktree, run `dotnet H:/My-Projects/speakflow/speakflow-issue-7/backend/src/Speakflow.Api/bin/Release/net10.0/Speakflow.Api.dll validate-content --content-root content/lessons`. Record exact command, exit code and output against the actual delivered directory, not a fixture. This uses the existing #7 `validate-content` entry point without building or modifying #7.
5. Compare #7's branch/HEAD/status and every one of the 257 baseline path hashes to `.work/32/ticket-7-readonly-baseline.json`; no native commands, build, test or write may run in #7. Review all tracked/untracked proposed files and check scope, secrets and whitespace. Record validation source state and scoped review separately.
6. Prepare an ignored local #7 integration handoff with hash, files, commands/results, outstanding exact-command/seed/catalog evidence and dependency ordering. Prepare a draft PR to `main` with `Closes #32` and an explicit do-not-merge condition until catalog integration evidence is available. Parent handles the concrete publication proposal and fresh approval gate.

No new SQL/API checks are authorized here. #7's earlier isolated 13/13 SQL probes support compatibility only: its overall repository delivery validation remained FAIL. They cannot establish #32 integration completion.

## Original Acceptance Mapping

Numbers reference the exact seven criteria in [spec.md](spec.md).

| Criterion | Native tasks | Evidence and remaining gate |
| --- | --- | --- |
| 1 | T001 | Author/source and exact-package review coordination already evidenced in intake/approval. |
| 2 | T004, T011, T012 | All files imported and proposed; commit and focused draft PR remain gated on fresh publication approval. |
| 3 | T001, T005 | Recorded Hoàng approval of unchanged archive satisfies editorial review; preserve bytes, do not self-certify. |
| 4 | T005–T007 | Independent integrity/inventory plus real CLI on actual #32 content; results not yet run at Plan. |
| 5 | T001, T010 | Approval comment 7455578324, no revisions requested; no custom reviewer checkbox changes. |
| 6 | T007, T013 | Existing DLL entry-point validation supplies local schema evidence; original exact `dotnet run --project …` remains a post-#7-integration gate. |
| 7 | T010, T014 | Local integration handoff now; coordinated seed and authenticated 14-lesson catalog verification later, with #7 kept open. |

## Completion Boundaries

Passing local proposed-diff validation requires all scoped content checks above, not completion of future commit/PR/integration actions. Report unfulfilled full issue acceptance explicitly rather than failing otherwise passing local technical validation solely because publication is not yet approved. Conversely, missing CLI/integrity/baseline evidence fails local validation. Do not claim the issue is complete or merge-ready before T012–T014 are evidenced.

Auto's selected stages authorize bounded implementation after parent accepts this plan; no extra Plan approval is required. A material content/schema change must stop for reviewer reconciliation. Publication remains a separate fresh exact-batch approval.
