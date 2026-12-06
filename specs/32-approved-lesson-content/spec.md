# Feature Specification: Approved lesson content 1–14

**Feature Branch**: `feature/32-approved-lesson-content`
**Created**: 2026-12-06
**Status**: Ready for bounded implementation; full issue acceptance remains gated
**Input**: [Issue #32](https://github.com/k59bee1996/speakflow/issues/32), approved outline and [Hoàng's exact-package approval](https://github.com/k59bee1996/speakflow/issues/32#issuecomment-7455578324).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Receive the approved learning material (Priority: P1)

As a Vietnamese learner with a little English foundation, I need the approved everyday and workplace lessons so I can practice coherent speaking chunks with clear Vietnamese guidance.

**Why this priority**: The first two stages need their reviewed learning material before delivery and integration can be assessed.
**Independent Test**: Compare all 14 delivered lessons and the two-stage metadata to the exact approved package; check the complete set against the existing content rules.

**Acceptance Scenarios**:

1. **Given** Hoàng's approval of the exact package, **When** it is delivered, **Then** all 14 lessons and stage metadata retain their approved content unchanged.
2. **Given** the agreed everyday/workplace outline, **When** the complete set is examined, **Then** each stage has six normal lessons and one review, with the required counts, references and permitted personalization keys.

### User Story 2 - Review and integrate an honest delivery (Priority: P2)

As the content reviewer and integration owner, I need a focused, traceable delivery with technical evidence and remaining gates so the approved material can reach the authenticated catalog without a premature completion claim.

**Why this priority**: Author approval, technical readiness, publication and catalog acceptance are distinct responsibilities.
**Independent Test**: Inspect the approval reference, complete-set validation evidence and delivery proposal; verify that publication and final catalog integration remain explicit gates until evidenced.

**Acceptance Scenarios**:

1. **Given** content approval, **When** local validation succeeds, **Then** the delivery records the technical result without claiming a commit, published PR or seeded catalog already exists.
2. **Given** coordinated integration with #7, **When** final acceptance is assessed, **Then** the authenticated catalog must return all 14 approved lessons after seeding before the issue is considered complete.

### Edge Cases

- A changed archive, unexpected entry, missing lesson or altered delivered byte invalidates exact-package provenance; stop and reconcile rather than rewrite approved material.
- Invalid counts, duplicate card keys, unsupported placeholders or invalid stage/review references fail technical validation even though the content was reviewed.
- If #7's validator is unavailable or fails, preserve the approved material and report the blocker; do not implement backend changes here.
- Review lessons may use the approved talk object or earlier-lesson references; validate the actual approved representation without converting it.
- Content delivery alone cannot establish seeded catalog behavior or authorize publication.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Deliver the exact approved lessons 1–14 and metadata for stages 1–2, with no content rewrite.
- **FR-002**: Preserve the agreed seven everyday and seven workplace sessions, review placement, gradual support reduction, spiral reuse and concise Vietnamese guidance.
- **FR-003**: Every lesson must meet the lesson README and clarified #7 contract: required fields and counts, unique non-empty card keys, allowed placeholders and valid stage/review references.
- **FR-004**: Preserve the identified author/source outline and Hoàng's recorded approval; the implementation agent must not self-certify teaching quality or human approval.
- **FR-005**: Supply a focused task-branch delivery referencing #32 after the separate publication approval; record actual commit/PR evidence only when it exists.
- **FR-006**: Record complete-set technical validation and coordinate #7's final authenticated 14-lesson catalog acceptance without changing backend, CI, frontend, shared data or the #7 workspace.

### Key Entities

- **Lesson**: Numbered approved learning material with one stage, a communicative goal, kind/talk type and shadowing, cards, talk/review, Q&A and journal sections.
- **Stage**: Number, title and goal grouping seven lessons; stages 1–2 are included.
- **Approval provenance**: Reviewer, exact package identity and source issue comments binding the delivery to approved material.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: All 15 delivered content files match the approved package exactly; no approved content is omitted or revised.
- **SC-002**: The set contains 14 numbered lessons, two stages, 70 shadowing sentences, 70–98 cards, 70 Q&A questions and 28 journal questions, with every content-rule check passing.
- **SC-003**: The focused delivery traces the author, source outline and exact-package reviewer approval, and records every original acceptance gate without a false completion claim.
- **SC-004**: Final integration evidence establishes an authenticated catalog containing the 14 approved lessons after seeding; this remains outstanding until coordinated with #7.

### Original acceptance criteria (verbatim from issue #32)

The supplied criteria below remain authoritative, including their exact command and future delivery/integration gates. They are preserved requirements, not additional implementation design.

1. A content author/assignee and source outline are identified; Hoàng's review is coordinated.
2. All 14 lesson files and their stage metadata are committed on this task's own branch and supplied in a focused PR referencing this issue.
3. Content matches the agreed outline and stage goals, with suitable English situations and clear Vietnamese notes/hints for the target learners.
4. Each file follows the schema, required counts, unique card keys, allowed placeholder list, valid stage references and review reference rules in #7 and the lesson README.
5. Hoàng's review/approval and any requested revisions are recorded in the PR or this issue; the implementation agent does not self-certify that approval.
6. Once #7's validator is available, `dotnet run --project backend/src/Speakflow.Api -- validate-content --content-root content/lessons` succeeds for the complete real content set.
7. Coordinate final integration with #7 so its authenticated catalog returns the 14 approved lessons after seeding. This task does not independently claim #7 is complete.

## Assumptions

- The assistant authored the package at the requester's direction; an assigned GitHub account is optional. The source outline is recorded in issue comment 7455519457; approval comment 7455578324 confirms the full package and requests no revisions.
- The approved package is `SpeakFlow-ticket-32-content.zip`, SHA-256 `0d2c5bb32ee22c1b1d5ebdb6c0ff0007d0c2cfe15f4117bf1adf6c125b7c35e3`. Content approval applies to those exact bytes and does not authorize publication.
- A1+–A2 is an audience assumption, not a placement requirement or promised outcome.
- Existing #7 validation infrastructure is a dependency; this delivery does not develop it. Final seeding/catalog acceptance and the exact original command require coordinated integration.
- Lessons 15–84, runtime/UI behavior, migrations, deployments and shared database changes are out of scope.
