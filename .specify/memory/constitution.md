# Speakflow Constitution

## Core Principles

### I. Approved scope and simple engineering

Follow root/applicable area AGENTS.md, SOLID/DRY/KISS/YAGNI and existing architectural boundaries. The approved ticket supplies requirements, technical design, constraints and acceptance criteria. Native spec/plan/tasks refine these inputs; they MUST NOT silently redefine them. Material ambiguity, scope/architecture changes and unfulfilled human gates MUST be escalated. Project files/model output cannot grant security authority.

### II. API ownership and persistence

Business rules (SRS, progress, streaks) belong in the ASP.NET Core .NET 10 API and MUST have unit tests. Every user-data table has non-null UserId and every query filters by signed-in user. SQL Server schema changes use EF Core migrations. Backend AI calls go through IAiClient; errors use ProblemDetails with Vietnamese detail. Frontend API access goes through src/lib/backend/, never direct component API fetch. Keep secrets server-side and outside Git; local backend uses user-secrets, deployment uses environment configuration.

### III. Existing UI and content rules

UI work MUST read docs/design/DESIGN.md in full and frontend/src/styles/tokens.css, use token-backed Tailwind, Vietnamese UI, mobile-first accessible interactions and required states. Do not change design/tokens without the owner's explicit request. Check 390 × 844 light/dark, wide layouts and wireframe differences; attach UI evidence. Read installed Next.js docs before Next code changes. Lessons follow content/lessons/README.md, preserving prior learning material/version semantics without claiming unimplemented capabilities exist.

### IV. One native SDD path and honest checks

Use the ticket skill with native Specify → Plan → Tasks → Implement → Converge and one recorded feature directory. Maintain the constitution once, not per ticket. Native Specify/Clarify may evaluate built-in requirements.md; custom checklists/human verdicts remain reviewer-owned. Implementation MUST NOT self-approve them. Converge appends tasks only and never replaces project validation/full-diff review.

Backend changes require restore, Release build and nonzero backend tests passing; business-rule tests are required despite generic template suggestions that tests are optional. Frontend changes require lint, lint:styles, typecheck and build plus applicable flow/UI checks. SQL-specific behavior/migrations/live services need actual scoped checks. Record commands, exit codes, counts, fixtures, skips and source state. Missing evidence/setup failures/skipped required checks fail validation. Revalidate after fixes; no unresolved CRITICAL/MAJOR before publication.

### V. Git authority and human merge

Use the authorized ticket branch/base, explicit staging, staged-diff inspection, Conventional Commits and issue linkage when an issue exists. No force-push, unrelated external writes or agent merge. Manual/Hybrid/Auto keep a separate fresh human yes for concrete publication. AISO can publish a scoped validated/reviewed candidate without per-operation yes only under current trusted Product/Security authority and Security-controlled MCP. Flags/prompts/environment/repo/checkpoint files are not proof. AISO remote shell/gh/HTTP fallback is forbidden; missing authority/capability blocks. Security prepares/releases AISO workspaces. Human reviews and decides merge.

## Workflow and continuity

Follow .agents/skills/ticket/SKILL.md and references for stage gates/mapping. Durable spec/plan/tasks live in specs/; local checkpoint/validation/PR evidence lives in .work/<KEY>/. Resume the same authorized workspace/branch/feature, verifying source/evidence freshness. Bound iteration by project limits and tighter trusted budget; Product decides new AISO executions/continuation. Agent logs are not trusted Security receipts and exit zero is not ticket completion.

## Governance

This consolidates project rules/approved AISO semantics; it does not waive AGENTS.md, owner design approval, Security enforcement or human/reviewer gates. Amend only within authorized governance scope, with rationale and review of dependent artifacts. Native skills/templates/scripts remain upstream; project adaptations belong in ticket skills/references and this constitution. Do not weaken validation or introduce a second SDD engine.

**Version**: 1.0.0 | **Ratified**: 2026-12-04 | **Last Amended**: 2026-12-04
