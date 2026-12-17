# Implementation Plan: Lesson progress

## Summary

Use the current ordered lesson catalog and signed-in profile to calculate completion, available practice, and overall count. Keep completion rules in the API and render the returned state on Hôm nay and the practice screen.

## Technical Context

.NET 10, EF Core and SQL Server, with the existing SQLite API test host. Next.js App Router, the existing backend proxy, and token-backed Tailwind. Area rules read: `AGENTS.md`, `frontend/AGENTS.md`, `backend/AGENTS.md`, `docs/design/DESIGN.md`, and `frontend/src/styles/tokens.css`. The task edits frontend and backend. Lesson content is consumed through the existing API.

## Constitution Check

Authenticated API endpoints own the business rules. Progress uses the existing user-owned profile field and transaction/retry conventions. UI uses the existing proxy, Vietnamese controls, and local session header. No dependencies, environment variables, or schema changes are required. Validate with the named criteria tests, project checks, and full diff review before publication.

## Project Structure

- `backend/src/Speakflow.Api/Features/` holds the progress policy and lesson endpoint integration.
- `backend/tests/Speakflow.Tests/AisoApprovedCriteriaTests.cs` covers the approved criteria through authenticated requests.
- `frontend/src/lib/backend/` and the proxy route carry typed catalog, practice, and progress requests.
- `frontend/src/components/TodayView.tsx` displays the count, current action, and catalog.
- `frontend/src/app/lessons/[number]/page.tsx` and `frontend/src/components/LessonPracticeView.tsx` present the five parts and permit resume or practice from part one.

Design details are in [research](research.md), [data model](data-model.md), and [API contract](contracts/progress.md). [Quickstart](quickstart.md) lists verification steps.
