---
name: ticket-implement
description: Implement only an approved ticket plan and record concrete changes.
---

# Ticket Implement

Read the canonical `.agents/skills/ticket/SKILL.md` for selection, mode gates, repository setup/resume, handoff format and safety. Do not independently fetch, rebranch or cross PR gates.

Inputs: authorized `.work/<KEY>/01-plan.md`, `.work/<KEY>/00-context.md`, applicable repository instructions and recorded repo/base SHA/branch/worktree. Confirm plan approval where required by the mode and verify the checkout is safely on the recorded existing ticket branch before editing. If absent or unsafe, stop and report what is needed.

Read [Spec Kit mapping](../ticket/references/speckit.md) and, in AISO, [AISO authority](../ticket/references/aiso.md). Resolve the existing native feature directory from context/checkpoint; `01-plan.md` links to its authorized `plan.md`/`tasks.md`. Verify source state, branch and required checklist/human gates before native `speckit-implement` in the assigned runtime. Do not mark reviewer-owned checklists or answer their gate yourself.

Implement only native tasks/plan and approved acceptance criteria. Read area rules before editing. Use authorized dependencies, commands and conventions. Stop for product/architecture decisions, expanded scope or dependencies outside the authorized plan. Preserve unrelated changes; never stash, discard, force-switch, commit to default/release branches or expose secrets. Do not commit, push or open PRs in this stage.

After native Implement, run `speckit-converge` against the same artifacts. It only appends unmet work to tasks.md and never edits code/spec/plan. Complete remaining scoped tasks via Implement within the canonical retry/execution budget; stop rather than redefine requirements or launch another execution. Clean convergence does not replace Validate or full-diff Review.

Output: `.work/<KEY>/02-implementation.md` with native paths/task progress/convergence result, files changed, implementation details, acceptance-criteria mapping, deviations, commands/results, known issues, identities and follow-up. Update `checkpoint.md` with candidate/source state and remaining work. Track retry attempts. Do not claim validation or review complete.

Exit criteria: authorized changes represented by the artifact and full tracked/untracked diff, deviations disclosed and no unsupported claims. If blocked, stop without a completion claim. Return the canonical handoff.
