# Feature Specification: Lesson progress

**Feature**: [Speakflow #8](https://github.com/k59bee1996/speakflow/issues/8)

## User Scenarios & Testing

### User Story 1 — Complete a lesson and unlock the next one (Priority: P1)

1. Completing the fifth distinct part completes the lesson, advances the count by one, and unlocks the next lesson when present.
2. Marking the current lesson complete after two parts does the same immediately, without a confirmation dialog.

### User Story 2 — See the next available lesson and overall progress (Priority: P1)

1. With at least three unfinished lessons supplied in arbitrary order, only the first unfinished lesson in numerical order can be started or marked complete.
2. With three completed lessons in a catalog of twelve, show 3/12.

### User Story 3 — Resume practice without losing credit (Priority: P2)

1. After manually completing a partial lesson, reload and reopen it. Resume the unfinished parts or start practice again. Completion and the count are preserved.
2. When all lessons are complete, completed lessons remain open and no next lesson is shown. An empty catalog shows 0/0.

## Requirements

- **FR-001**: Save distinct finished practice parts for each signed-in learner and lesson.
- **FR-002**: Complete a lesson after all five parts or the learner’s manual action. Repeated actions may only count once.
- **FR-003**: Allow practice in completed lessons and the first incomplete lesson in the current numbered catalog.
- **FR-004**: Show completed lessons out of the current catalog total and update availability after either completion action.
- **FR-005**: Restore progress after reload. Let learners resume and repeat completed lessons while retaining their credit.

**Scope**: Lesson progress and access, with authored material for the five parts. Schedule, separate statistics, and undoing completion are outside #8.

**Assumption**: The learner confirms a practice part after working through its material. Credit persists when repeating practice.

## Success Criteria

- **SC-001**: All five acceptance scenarios supplied for #8 pass with the current catalog and a signed-in learner. Replaying the same completion action never increments the count twice.
