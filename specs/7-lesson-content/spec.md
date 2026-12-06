# Feature Specification: Lesson content delivery

**Feature Branch**: `feature/7-define-lesson-model-sessions-1-14`
**Created**: 2026-12-05
**Status**: Approved for implementation by user `tôi duyệt` on 2026-12-06 (Asia/Saigon); reviewed content from #32 was integrated into `main` by [PR #33](https://github.com/k59bee1996/speakflow/pull/33)
**Input**: [Issue #7](https://github.com/k59bee1996/speakflow/issues/7), refreshed 2026-12-05. Authored content is supplied by [#32](https://github.com/k59bee1996/speakflow/issues/32).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Check content before loading (Priority: P1)

As a content maintainer, I can check the complete lesson directory without database access, so errors are found before any saved material changes.

**Why this priority**: Invalid input must never cause partial publication.
**Independent Test**: Check valid/invalid temporary content sets without database configuration; assert counts and file/field diagnostics.

**Acceptance Scenarios**:

1. **Given** a nonempty valid set and stage metadata, **When** checked, **Then** validation succeeds and the lesson count excludes metadata.
2. **Given** a wrong count, token, document shape, duplicate number/key or invalid cross-document reference, **When** checked, **Then** validation fails naming the file and field/index.
3. **Given** empty/missing/unreadable input or an unexpected JSON file, **When** checked, **Then** validation fails rather than accepting zero files or ignoring content.

### User Story 2 - Load content safely and repeatably (Priority: P1)

As an operator, I can load checked content as one complete batch and see what changed while preserving existing learning data.

**Why this priority**: Repeat loads must not duplicate lessons or erase cards/reviews.
**Independent Test**: On a disposable migrated store, load twice, edit one sentence, vary formatting and inject a write failure; compare records, versions and learning data.

**Acceptance Scenarios**:

1. **Given** new valid content, **When** loaded, **Then** each lesson starts at version 1 and processed/inserted/updated/unchanged lesson counts are printed.
2. **Given** identical content or only formatting/property-order changes, **When** reloaded, **Then** zero rows are duplicated or updated and versions stay unchanged.
3. **Given** one sentence changed, **When** reloaded, **Then** only that lesson advances one version. Files absent from a later load do not delete saved rows.
4. **Given** any input or write failure, **When** loading, **Then** the whole batch is rejected without partial changes.
5. **Given** existing cards/reviews, **When** upgraded and loaded, **Then** data, current card operations and learning reset behavior are preserved.

### User Story 3 - Read personalized lessons (Priority: P2)

As a signed-in learner, I can read the ordered shared catalog and full lessons with my own facts filled in.

**Why this priority**: Learners need usable, private personalized content after loading is reliable.
**Independent Test**: Load fixture lessons and different facts for two users; exercise reads with each session and anonymously.

**Acceptance Scenarios**:

1. **Given** saved lessons, **When** a signed-in user reads the catalog, **Then** number, stage, title and kind are ordered by number without progress/locking filters.
2. **Given** `{{company}}` and the user's company fact, **When** the lesson is read, **Then** the fact replaces the token in string values while original field names/shape and stored content remain unchanged.
3. **Given** missing facts or tokens inside fact values, **When** read, **Then** missing tokens stay literal and inserted values are interpreted only once; another user's facts never appear.
4. **Given** an absent lesson including 99, **When** read, **Then** the result is missing. An anonymous read is rejected by the existing authentication policy.

### User Story 4 - Deliver approved lessons 1–14 (Priority: P2)

As the product owner, I receive all fourteen reviewed lessons and their authored stage metadata, protected by automated checks on every push and proposed change.

**Why this priority**: Infrastructure fixtures alone do not deliver teaching content.
**Independent Test**: After #32 supplies approved files, validate the entire committed directory, load it into an empty disposable store and confirm catalog numbers 1–14. Invalid and empty sets must fail automated validation.

**Acceptance Scenarios**:

1. **Given** approved content from #32, **When** integrated, **Then** all 14 real lessons and referenced stage metadata pass checks and are available in order.
2. **Given** invalid or empty committed content, **When** automated checks run, **Then** checks fail with diagnostics without database secrets.

### Edge Cases

- Filename/number mismatch; duplicate lesson, stage or card keys; missing metadata; malformed JSON; missing fields/wrong types; wrong collection sizes.
- Review-reference arrays must be nonempty, distinct and refer to earlier lessons in the checked set; normal lessons cannot use this form.
- Recursive unknown/malformed tokens fail, including unclosed, stray or nested delimiters. Keys are never substituted.
- Text and array order affect versions; object-property order and insignificant formatting do not. Metadata-only changes do not advance lessons.
- Upgrades cannot infer old card language/provenance. Shared lessons/stages have no user owner; personal facts always do.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Check `L001.json`–`L084.json` with unique filename-matching numbers 1–84 and `stages.json` containing unique numbered stages 1–12 with authored title/goal; reject unexpected JSON files and empty lesson sets.
- **FR-002**: Require number, stage, title, goal, kind normal|review, talk type fluency|accuracy; exactly 5 shadowing text/note entries, 5–7 cards with key/frontEn/back/hintVi, exactly 5 QA questions and 2 journal questions.
- **FR-003**: Normal talk requires prompt/context and exactly 4 name/sample/keywords steps. Review talk may instead be a nonempty distinct array of earlier lesson numbers in the checked set. Card keys are nonempty/unique per lesson; each lesson stage exists in metadata.
- **FR-004**: Recursively validate text placeholders against company, role, years, area, previous, project, result, goal; reject unknown/malformed tokens with file/field/index diagnostics.
- **FR-005**: Provide database-independent validation and explicit content-directory selection, defaulting to the repository lesson directory when launched at its root; invalid input returns command failure.
- **FR-006**: Validate the whole set before writes. Upsert stages/lessons by number in one atomic batch against an already upgraded store; do not delete absent rows or update unchanged content. Print lesson counts separately from metadata.
- **FR-007**: Start new lessons at version 1; content changes advance only the affected lesson once. Object-property order/insignificant formatting do not affect versioning; arrays and text do.
- **FR-008**: Add optional bilingual-front/provenance storage while preserving cards, reviews, current card contracts and reset behavior; do not infer legacy language/source or create lesson cards here.
- **FR-009**: Store facts uniquely by user/key; provide no fact-editing operation in this issue.
- **FR-010**: Use existing authentication for ordered catalog/full lesson reads, missing results for absent numbers including 99, and Vietnamese user-visible errors.
- **FR-011**: Replace tokens only in string values with the current user's facts; leave missing values literal, insert facts once, and preserve keys/stored content.
- **FR-012**: Integrate approved real L001–L014 and referenced stages from #32. Fixtures prove infrastructure only and cannot satisfy delivery acceptance.
- **FR-013**: Validate all committed content on every push/pull request, failing invalid/empty sets. Preserve required backend checks and tests for every validation rule, cross-file cases, isolation, idempotency/versioning and atomic failure.

### Key Entities *(include if feature involves data)*

- **Stage**: Shared numbered authored title/goal, referenced by lessons.
- **Lesson**: Shared numbered content, stage, kind, talk type, full document, fingerprint and version.
- **User fact**: Key/value owned by exactly one learner.
- **Card**: Existing learner-owned card with optional language/provenance fields; reviews keep their references.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Every specified invalid category fails with file/field diagnostics; invalid/interrupted loads leave zero partial batch changes.
- **SC-002**: A repeat load creates zero duplicates/updates/version changes; one sentence change advances exactly one lesson version by one.
- **SC-003**: Empty and populated stores upgrade with zero lost cards/reviews and current card operations still usable.
- **SC-004**: Two users see only their own facts, missing tokens stay literal, anonymous reads fail, and stored lesson content stays identical.
- **SC-005**: Final delivery contains all 14 reviewed lessons and referenced stages from #32; its catalog lists exactly lessons 1–14 in ascending order.
- **SC-006**: Every push/pull request checks real content; empty/invalid sets fail and required backend checks pass before acceptance.

## Assumptions

- This specification records the refreshed #7 requirements approved through the Hybrid plan gate.
- #1 is closed. #32 supplied the final text and stage titles/goals. [Hoàng's approval](https://github.com/k59bee1996/speakflow/issues/32#issuecomment-7455578324) covers the archive SHA-256 `0D2C5BB32EE22C1B1D5EBDB6C0FF0007D0C2CFE15F4117BF1ADF6C125B7C35E3` delivered by PR #33. Infrastructure tests use separate fixtures.
- Repository files are the sole content source. Historical session snapshots/progress remain #8; lesson-card creation/front changes remain #12; fact writes remain #13.
- Detailed text/keyword typing and canonicalization are proposed in design artifacts for approval. No authored outline/text/stage title is invented. Frontend, deployment and shared/production-store writes are outside scope.
