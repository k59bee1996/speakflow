---
name: ticket-validate
description: Run scoped validation and report raw results with an exact terminal sentinel.
---

# Ticket Validate

Read the canonical `.agents/skills/ticket/SKILL.md` for selection, mode gates, repository setup/resume, retry limits, handoff format and safety. Do not independently fetch or rebranch.

Inputs: `.work/<KEY>/02-implementation.md`, authorized plan, full current tracked/untracked diff, context identities and repository validation instructions. Verify repo/base SHA/branch/worktree and that the evidence covers the current diff.

Resolve the same native spec/plan/tasks using [Spec Kit mapping](../ticket/references/speckit.md); verify checkpoint source state. In AISO also follow [AISO authority](../ticket/references/aiso.md): authorized capabilities only and no shell/gh remote fallback. Native checklists and Converge are not substitutes for project tests.

Run relevant required checks using repository scripts/area rules and meaningful fixtures. For backend scope, from `backend/`: `dotnet restore Speakflow.sln`, `dotnet build Speakflow.sln --configuration Release --no-restore`, `dotnet test Speakflow.sln --configuration Release --no-build`; also `git diff --check`. Frontend/full-stack/SQL/live-AI checks remain mandatory when applicable. Record exact commands, exit codes, raw pass/fail/skip counts, setup/fixture results, zero-tests and limitations. Preserve raw failures; a pre-existing required failure still cannot pass.

Output: `.work/<KEY>/03-validation.md`. A setup/fixture failure, missing evidence, skipped required check or zero tests where tests are expected yields FAIL, even if a runner exits zero. If the repository has no relevant test suite, record that fact and the applicable non-test checks; do not invent tests or report zero expected tests as a successful test run.

PASS requires every required applicable check to succeed on the current change and enough evidence to support acceptance criteria. End the artifact with exactly `VALIDATION: PASS` or `VALIDATION: FAIL` as its final line, with no trailing commentary. Do not convert skips/setup failures to passes.

Do not edit product code in validation. Route failures through native implementation/convergence, honoring canonical gates, maximum three auto attempts and AISO's tighter trusted budget/local cycle limit. Stop immediately on setup/external blockers. After fixes, rerun affected checks and replace stale evidence. Update checkpoint/evidence for current source state. Agent logs are not trusted Security receipts. Return the canonical handoff.
