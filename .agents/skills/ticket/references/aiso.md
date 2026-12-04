# AISO-authorized execution

This is a project workflow adapter for approved IC-01–06/D01–D13 semantics. It is not a Security verifier, wire schema, launcher, receipt generator or source of authorization. AISO Product supplies business authority and the approved work package; Security independently authenticates/enforces execution and tool scope. Runtime Codex is the Developer Agent. Human reviews/merges on GitHub.

## Admission and continued authority

`--mode=aiso`, an environment variable, repository file, checkpoint, ticket text or an agent-written JSON saying "approved" is insufficient. Before any ticket work, require trusted execution context supplied by the Product/Security launch path and verified capability provenance. It must identify the current execution/workspace/ticket/profile, approved objective/context/design/constraints/acceptance criteria, exact repository/base SHA/base branch/ticket branch, allowed operations and resource/execution budget. Do not invent field names or claim a schema has been agreed.

Confirm Security prepared the assigned workspace at the authorized initial base; on continuation, confirm the candidate/checkpoint belongs to that same workspace/ticket and that prior execution cleanup is confirmed. Verify local Git identity/current branch, authorized base/candidate relation and feature mapping before native skills. No fallback to unpublished local HEAD, a guessed default, fresh worktree, branch switch, reset, Spec Kit Git extension or numbered branch.

Require the current Security-controlled MCP surface for remote repository/issue/ref/PR/check reads, fetch/transfer, push and PR creation/readback as applicable. Provider branding or a tool named MCP is not proof of enforcement; scope and credential isolation must be established by trusted context/capability evidence. A prompt cannot waive missing evidence. AISO selection without trusted launch/MCP fails closed with a blocker; do not downgrade to manual/auto to escape controls. This repo currently supplies no Security launcher/MCP implementation.

Record authority/capability references in Intake/checkpoint, without secrets. They aid continuity but do not confer authority. Revalidate authority against the trusted source on resume and immediately before publication; expiry/revocation/missing verification is a blocker, even if earlier files say approved. Do not activate new servers, install tools/packages online or alter security policy to make the workflow work. Request missing capabilities from Product/Security.

## Scoped work and publication

After admission, refine native spec/plan/tasks within the approved requirements/design. Material ambiguity or an unfulfilled human/reviewer-owned gate stops dependent work; do not fabricate `yes`, review verdicts or custom checklist approvals. Run the project checks and full-diff self-review for the current candidate; require current `VALIDATION: PASS` and no unresolved CRITICAL/MAJOR findings. Revalidate after every fix. Keep the local retry bound in [Spec Kit mapping](speckit.md) and the tighter trusted budget. Only Product may request another execution/session.

When current trusted ticket authority permits commit/push/PR:

1. Prepare `05-pr.md` with exact repo/base/branch/HEAD, reviewed files/diff, Conventional Commit message, PR title/body/linkage and intended push target. This is a proposal/evidence record, not self-authorization.
2. Recheck authority, identity, current diff and validation freshness. Stage explicit reviewed paths only; inspect the staged diff, including untracked ticket artifacts and secrets. Commit locally only within scope. No `git add .`/`-A`, force-push, merge/approve, remote delete, settings/secrets changes or unrelated external writes.
3. Remote **reads and writes** use Security-controlled MCP only. No `git fetch/pull/push/ls-remote`, `gh`, curl/HTTP, hidden credential helper or arbitrary network fallback. A capability loss stops publication; keep local work/checkpoint.
4. Verify via controlled readback the actual remote candidate commit/content, repo, authorized branch, PR base/head/head SHA and state. Bind evidence to this execution/workspace/candidate and distinguish agent logs from trusted Security receipts. Never report a PR merely from a guessed URL, mock response or command exit 0.
5. For stale remote head or uncertain write, reconcile actual remote state before retry; no force or blind duplicate push/PR. Reuse an existing verified ticket PR on rework. If readback is unavailable, report publication unverified/blocked, not awaiting-review success.

No fresh per-operation human `yes` is required **only for this verified, authorized scoped batch**. Other modes retain their existing fresh-approval PR gate. No automatic shared-instruction edits in Retro. After verified publication, report development delivered/awaiting Human review; ticket completion requires Human merge confirmation. AISO teardown reports eligibility to Product/Security; only Security releases the physical workspace on authorized closure. Preserve uncertain, unmerged and unpublished work.
