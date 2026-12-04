# Speakflow implementation result — Spec Kit / AISO readiness

**Date:** 2026-12-04 (Asia/Saigon). **Local integration implemented and checked; real AISO end-to-end readiness remains blocked.** No business ticket was implemented, no project commit/push/PR/merge or GitHub setting change was performed.

## Workspace and scope

- Repository: `k59bee1996/speakflow`; branch **`chore/speckit-aiso-readiness`**.
- Worktree: `H:/My-Projects/speakflow/speakflow-speckit-aiso`.
- Base/unchanged HEAD: `250bac5da2a0ca02dfe938ac1ce57fc9625dcc98`, fetched `origin/main` at intake. Changes remain unstaged/uncommitted for review.
- Original checkout stays on `main` at `1a69200262bffd7998733d13da98aa47e7ecb915`, preserving its unpublished `.gitignore` commit and untracked reference context report.
- Human authorized local checkout/implementation/resume. This maintainer task was **not** run as an AISO-authorized ticket. No integration issue number was supplied or fabricated. Publication still needs the existing concrete-proposal/fresh-approval gate.
- Inputs read: supplied implementation prompt, AISO Integration Contract v1, architecture decisions found at `H:/My-Projects/documents/AGENT_EXECUTION_ARCHITECTURE_DECISIONS.md`, original reference context, root/all area rules, ticket/stage skills and Claude adapter. No additional architecture/contract was designed.

## Changes

| Files | Result |
|---|---|
| [`.specify/`](.specify/README.md), `.agents/skills/speckit-*/SKILL.md` | Official pinned native Codex integration: 9 skills, templates, Python helpers plus generated PowerShell fallback, metadata, license and provenance hashes. No extensions/presets/runtime events enabled |
| [constitution](.specify/memory/constitution.md) | Project rules consolidated once: API ownership/migrations/IAiClient/errors/tests; UI design/content rules; approved scope, native SDD, authority and human merge |
| [ticket entry](.agents/skills/ticket/SKILL.md) and four stage skills | One native Specify → Plan → Tasks → Implement → Converge path; preserved validation/self-review/PR/retro/teardown; existing manual/hybrid/auto publication approval retained |
| [Spec Kit mapping](.agents/skills/ticket/references/speckit.md), [AISO authority](.agents/skills/ticket/references/aiso.md) | One feature directory, checkpoint/resume rules, explicit AISO admission/publication/refusal semantics; no verifier, launcher or invented wire schema |
| [AGENTS.md](AGENTS.md), [README](README.md), [Claude adapter](.claude/skills/ticket/SKILL.md), `.gitignore` | Entry/gates apply even to direct native-skill invocation; root rules stay 60 lines; scaffold is shareable while local state stays ignored; adapter discloses Codex-only integration |
| [native-helper tests](.specify/tests/test_native_workflow.py) | Real disposable-repo helper/provenance checks, without site-packages, providers or remote Git |

No frontend/backend application code, database migrations, environment configuration, design tokens, lessons or CI/protection settings changed. No Node/SQL Server/Docker/browser/live-AI provisioning was done.

## Exact Spec Kit baseline and invocation

- Release **v1.4.7**, upstream commit **`d368e78c2a790f0312b09ec599edde34404a1b1d`**: [official source](https://github.com/github/spec-kit/tree/v1.4.7).
- Downloaded exact-commit archive, reviewed source/scripts/Codex integration, built and installed locally using uv into ignored `.work/speckit-aiso-readiness/tool-env/`. `specify version` reported **1.4.7**; Python **3.12.0**, Codex CLI **0.173.0**, Windows AMD64.
- Archive SHA-256: `1bd17f7d1ab64cac69c588089cee3ec67e46336f47a5f917b2230cb3f15375e4`.
- Actual scaffold command in a disposable directory:

```text
specify init --here --force --non-interactive --integration codex --script py --integration-options="--skills --events false"
```

Native generated files were copied into this worktree without editing their bodies; the project constitution replaces its scaffold template. [upstream.json](.specify/upstream.json) records command, source and per-file hashes. Native hashes normalize CRLF to LF to survive Windows/Linux Git checkouts; the archive hash remains raw bytes. [Setup guide](.specify/README.md) gives a reproducible exact-commit installation command. Source/scaffold pins do not claim a universal Python transitive dependency lock; target wheel/cache provisioning remains setup work.

Normal Codex entry: **`$ticket <KEY>`**. Native Codex chat skills are `$speckit-specify`, `$speckit-plan`, `$speckit-tasks`, `$speckit-implement`, `$speckit-converge`; optional Clarify/Checklist/Analyze and project Constitution are also installed. These are not shell commands. Steps run in the assigned runtime; the upstream CLI workflow runner is not a second entrypoint/agent launcher. Vendored Python/core helpers work without online install or installed CLI on the configured no-extension/no-preset path; provide Python 3.11+ as `python` in the approved baseline.

## Artifact / authority behavior

| Artifact | Role |
|---|---|
| `specs/<KEY>-<slug>/spec.md`, `plan.md`, `tasks.md` | Sole durable native SDD source, refined from the approved work package/design |
| Native supporting files/checklists | Native lifecycle; Specify/Clarify may evaluate built-in requirements checklist, custom reviewer-owned gates remain read-only to Implement |
| `.work/<KEY>/00-context.md` | Ticket/repository/base/branch/workspace/authority references and one exact feature mapping |
| `.work/<KEY>/01-plan.md` | Native artifact links and approval/authority evidence, no duplicate implementation plan |
| `.work/<KEY>/02-implementation.md` through `05-pr.md` | Existing implementation, validation, review and publication evidence |
| `.work/<KEY>/checkpoint.md` | Source state, mapping, progress, decisions, next stage, blockers and validation freshness; working evidence, not authorization |
| `.specify/feature.json` / `SPECIFY_FEATURE_DIRECTORY` | Local native feature pointer/explicit per-process override, independent of Git branch |

Resume checks actual source/branch/mapping against Intake/checkpoint/current trusted context, reuses the same native directory and stops on mismatch instead of rebranching or overwriting state. Native core has no auto-Git branch creation; Git extension is absent. AISO uses only the prepared assigned branch/base and retains it through Retro; workspace release belongs to Security on authorized closure.

`--mode=aiso` requests a path; it is never proof of authority. Current trusted Product/Security context and independently enforced capabilities are required before ticket work and rechecked for publication. Workspace files/environment/prompt assertions cannot grant that authority. Missing authority/MCP, wrong branch/base, unresolved human/reviewer gate, budget exhaustion or uncertain publication blocks dependent work. Approved scope may authorize local commit plus controlled-MCP push/PR without another per-operation human yes only after current validation and full-diff self-review. Exact staging, staged-diff inspection, Conventional Commits, issue linkage and remote commit/content/PR head/base readback remain required. No remote shell/gh/HTTP fallback, force, merge or unrelated writes. Manual/Hybrid/Auto keep fresh publication approval.

## Validation and evidence

All commands below actually ran on this **Windows worktree**, not the Ubuntu VM. Integration outputs are agent evidence, not trusted Security receipts.

| Check | Exit / actual result |
|---|---|
| `dotnet restore Speakflow.sln` from `backend/` | **0**, all three projects restored |
| `dotnet build Speakflow.sln --configuration Release --no-restore` | **0**, 0 warnings / 0 errors |
| `dotnet test Speakflow.sln --configuration Release --no-build` | **0**, **47 passed / 0 failed / 0 skipped**; nonzero suite |
| `python -X utf8 -m unittest discover -s .specify/tests -v` | **0**, **7 passed**, no failures/errors/skips; native hash integrity across CRLF/LF, content-change detection, branch preservation, same-feature fresh-process resume, plan preservation, prerequisite failures |
| skill-creator `quick_validate.py` for five custom ticket skills | **0** each; frontmatter/naming validation, not behavioral proof. Upstream skills retained unchanged; actual Codex discovery tested separately |
| Fresh `codex exec --sandbox read-only --json --output-last-message .work/speckit-aiso-readiness/fresh-codex-discovery.md <discovery-only prompt>` | **0**, catalog reported ticket and five core native SDD skills at this worktree; `DISCOVERY: PASS`. No tools/workflows were invoked by the child agent |
| Independent forward evaluation | Six synthetic decision traces: fake authority/MCP fallback, manual PR approval, assigned-branch mismatch, scoped publication/readback, conflicting resume pointer and reviewer-owned gate. Interpretive evaluation, not executed Security tests |
| Disposable native-SDD demonstration | Native skills followed inline with real helpers and fixture implementation; **6 fixture tests passed**, branch retained, fresh-process resume preserved plan, clean Converge left tasks unchanged |
| `git diff --check`, project-owned new-file whitespace and local-reference checks | **0 / PASS**; staged/unstaged/untracked integration scope reviewed |

Raw local backend logs: [.work/speckit-aiso-readiness/](.work/speckit-aiso-readiness/). Other evidence: [forward evaluation](.work/speckit-aiso-readiness/forward-evaluation.md), [fresh discovery](.work/speckit-aiso-readiness/fresh-codex-discovery.md), [synthetic report](.work/speckit-aiso-readiness/synthetic-result.md), fixture `evidence/commands.json`, `resume.json`, `convergence.json` and checkpoint. These files are intentionally ignored/local.

Review found an AISO Retro branch-switch contradiction and ambiguous stage reference paths; both were fixed and independently rechecked. Final scoped review found no unresolved CRITICAL/MAJOR. No required applicable local check was skipped or reported as a zero-test success. Frontend/SQL/live-AI checks are outside this workflow-only change, not weakened for future tickets.

The synthetic fixture is a tiny Python handoff renderer under `.work/.../synthetic/`, not the duplicate-options business ticket. It retained expected intermediate red results (missing implementation, then four blank-input failures) before six green tests. It has an unborn HEAD/no remote; no commit/publication. This demonstrates native in-session SDD/helper behavior and checkpoint reuse, not a trusted AISO execution.

## Live checks and remaining rollout blockers

1. **VM not exercised:** no Ubuntu VM access was used. Linux Python/Codex skill loading, .NET 10 installation, offline NuGet restore/build/test, resource sizing and persisted-workspace continuation remain unverified. Host success is not VM readiness.
2. **Trusted AISO path absent:** this repo implements project workflow semantics only. Security launch/authentication/current authorization, cleanup, controlled remote MCP/enforcement/readback and receipts were not supplied/verified. No wire schema was invented. AISO must fail closed until supplied.
3. **Host MCP startup failed authentication:** the fresh host Codex session attempted to initialize its existing `github` MCP and logged an authorization failure. This neither establishes a usable MCP nor proves Security ownership/enforcement. No credential file/value was read or printed, and no fallback was used for an AISO execution.
4. **GitHub review runner still offline:** live API returned one offline runner `speakflow-wsl`. Main protection still requires `Codex Review Gate`, strict base freshness and admin enforcement; human approval count is **0**. Reviewer workflow excludes Bot-authored/fork/draft PRs. Host `gh api user` returned `k59bee1996` / User, but the future controlled-MCP identity remains unknown. No protections were changed.
5. **No new CI/PR evidence:** historical [Backend CI success](https://github.com/k59bee1996/speakflow/actions/runs/41981101764) covers base `250bac5`, not this uncommitted diff. Current review/CI checks cannot validate this candidate until an authorized publication occurs. Human review/merge remains required by the operating model, even though GitHub currently requires zero human approvals.
6. **No first real ticket authorization:** the duplicate-options ticket remains a proposal. Real use needs separately approved issue/objective/design/scope, repo/base/branch, VM/toolchain, trusted execution capabilities and functioning GitHub review path. Merge the reviewed workflow baseline before provisioning it as an approved runtime baseline.

**Delivery state:** local implementation/validation complete; no project commits or PR URL to report. Publication and real AISO execution are not claimed. No additional discovery report was created.

## PR #31 review follow-up — 2026-12-05

The initial snapshot above predates publication. Initial integration commit `8c71c6e0652527bd4132519c2b94a767e46a3c67` was subsequently published as [PR #31](https://github.com/k59bee1996/speakflow/pull/31). Backend CI passed for that commit; its Code Review Gate identified two integration defects: native helpers could replace a conflicting feature pointer and accept a feature directory outside the repository.

The fix adds a project-owned [guarded runner](.agents/skills/ticket/scripts/run_speckit.py), leaving all pinned upstream skills/templates/scripts and provenance hashes unchanged. Before any native skill writes artifacts, the project entry runs its side-effect-free `check` with the exact feature directory recorded in ticket context/checkpoint. Every helper command then dispatches through that same runner. It checks explicit/persisted/inherited feature state and init root before invoking native code, rejecting conflicts, malformed pointers, traversal, external/nested directories and symlink/junction redirection without changing pointers or artifacts. Equivalent absolute/relative paths to the same safe feature remain valid. Root/canonical instructions apply this entry even when native skills are invoked directly; bare upstream Python/PowerShell helpers are not supported project entrypoints.

Validation: `python -X utf8 -m unittest discover -s .specify/tests -v` discovered **24 tests** on Windows: **23 passed, 0 failures/errors, 1 platform-conditional skip**. There are 17 project-guard test methods (16 executed here) plus the existing 7 native/provenance tests. The dangling file-symlink case is POSIX-only here because this Windows token cannot create file symlinks; its Linux execution is not claimed. Cases exercise all four dispatchable helpers and preflight, both conflicting pointer directions, inherited/persisted/explicit unsafe paths, malformed state, foreign init root, prefix lookalikes, directory and nested-artifact junctions, non-directory specs parents, valid new/resumed features and plan/branch preservation. Skill validation, changed-reference checks, root's 60-line cap and `git diff --check` passed. Tests use real subprocesses and disposable repositories; no product/VM/MCP/remote writes are performed by them. Backend code is unchanged; its prior 47-test CI pass is historical evidence, not a newly claimed backend run.

The runner is a project state adapter, not a sandbox or trusted authorization verifier. Generic raw upstream helpers retain their upstream switching/path behavior; arbitrary code bypassing the project entry still requires independent Security enforcement. VM/AISO authorization/capability rollout blockers remain unchanged. Local review-fix evidence is recorded under `.work/speckit-aiso-readiness/review-fix-*`; publication/re-review of this follow-up is reported separately rather than inferred from local test success.
