# Tasks: Lesson progress

## Phase 1: Setup

- [x] T001 Verify rules, restored revision, native artifacts, and available offline tools.

## Phase 2: Foundation

- [x] T002 Implement the progress policy and transactional writes in `backend/src/Speakflow.Api/Features/LessonProgress.cs` and `LessonEndpoints.cs` for [Profile.Checks and Catalog](data-model.md).
- [x] T003 Wire the typed backend helper and proxy in `frontend/src/lib/backend/client.ts`, `frontend/src/lib/backend/lessons.ts`, and `frontend/src/app/api/backend/[...path]/route.ts`.

## Phase 3: User Story 1

- [x] T004 [US1] Provide five practice parts, automatic completion, and immediate manual completion using `frontend/src/components/LessonPracticeView.tsx`, `TodayView.tsx`, and `frontend/src/app/lessons/[number]/page.tsx`.
- [x] T005 [US1] Verify AC1–AC2 in `backend/tests/Speakflow.Tests/AisoApprovedCriteriaTests.cs`.

## Phase 4: User Story 2

- [x] T006 [US2] Render count and ordered access controls in `frontend/src/components/TodayView.tsx`.
- [x] T007 [US2] Verify AC3–AC4 in `backend/tests/Speakflow.Tests/AisoApprovedCriteriaTests.cs`.

## Phase 5: User Story 3

- [x] T008 [US3] Resume or replay practice while keeping credit in `frontend/src/components/LessonPracticeView.tsx`.
- [x] T009 [US3] Verify AC5 and user isolation in `backend/tests/Speakflow.Tests/AisoApprovedCriteriaTests.cs`.

## Dependencies and delivery

T002 and T003 establish the contract. Story 1 delivers lesson completion, Story 2 surfaces access and overall count, and Story 3 completes re-entry. UI and test work can proceed independently once the contract is implemented. Validation follows implementation.
