---
name: ticket-plan
description: Produce a repository-grounded, approval-ready plan for a ticket workflow.
---

# Ticket Plan

Read the canonical `.agents/skills/ticket/SKILL.md` for selection, mode gates, repository setup/resume, handoff format and safety. This stage does not independently fetch, create a branch or bypass approval.

Inputs: `.work/<KEY>/00-context.md`, supplied expectations/docs, root `AGENTS.md`/`CLAUDE.md`, applicable area rules and repository evidence. Read rules for every area the plan may touch and state the files read. If context is missing, disclose it and ask or plan only from available artifacts; never invent requirements. Verify the exact repo, recorded base SHA, ticket branch and checkout/worktree path.

Read [Spec Kit mapping](../ticket/references/speckit.md) and, in AISO, [AISO authority](../ticket/references/aiso.md). Bind the recorded feature directory independently of Git. Follow native `speckit-specify`, `speckit-plan`, then `speckit-tasks`; optional Clarify/Checklist/Analyze only when needed. Use installed skill instructions in the current runtime, not a nested `specify workflow run`. Approved requirements/design remain the authority; stop for material ambiguity or expanded scope. Never invent a human/reviewer verdict to satisfy a native gate.

Output: the sole native `spec.md`, `plan.md`, `tasks.md` and relevant supporting artifacts in the recorded `specs/<KEY>-<slug>/`. Map acceptance criteria to bounded tasks/files/checks there. `.work/<KEY>/01-plan.md` contains only their paths, identities/rules, decisions requiring authorization and approval/authority evidence; do not duplicate the plan/task list. Update `checkpoint.md` with feature/source state and next step.

No product edits or unapproved dependencies. Do not create a fresh branch/worktree on resume. Exit only with a plan that supports an approve/revise decision; stop if essential scope cannot be determined. Manual/hybrid require explicit plan approval; auto uses its upfront stage authorization within confirmed scope. Verified AISO authority permits scoped refinement, not scope/design changes or self-approval of reviewer-owned gates. Return the canonical handoff.
