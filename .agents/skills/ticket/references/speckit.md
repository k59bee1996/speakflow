# Native Spec Kit mapping

Speakflow pins official GitHub Spec Kit **v1.4.7**, commit `d368e78c2a790f0312b09ec599edde34404a1b1d`. Provenance/setup and reproducible checks: [.specify/README.md](../../../../.specify/README.md). Native skill bodies, templates and scripts remain upstream-generated. Project policy and constitution constrain their use; do not fork their SDD implementation.

## One set of artifacts

| Ticket stage/evidence | Native artifact/operation |
|---|---|
| Intake: `.work/<KEY>/00-context.md` | Approved input, rules, identities and one exact `specs/<KEY>-<slug>/` mapping |
| Plan: `.work/<KEY>/01-plan.md` | Link/authorization record for that directory's `spec.md`, `plan.md`, `tasks.md`; no second specification, plan or task list |
| Specify | `$speckit-specify` refines the approved objective/acceptance criteria into `spec.md` and built-in `checklists/requirements.md` |
| Plan | `$speckit-plan` refines the approved technical design into `plan.md`, with research/model/contracts/quickstart only as relevant |
| Tasks | `$speckit-tasks` produces the single dependency-ordered `tasks.md`, including required project tests |
| Implement: `02-implementation.md` | `$speckit-implement` executes tasks and records actual changed files/results |
| Converge | `$speckit-converge` assesses current code against native artifacts; appends unmet scoped work to `tasks.md` only, or leaves it unchanged when clean |
| Validate/Review/PR | Existing `03-validation.md`, `04-review.md`, `05-pr.md`; links and evidence, not competing SDD artifacts |
| Continuation | `.work/<KEY>/checkpoint.md`: exact mapping, source revision/diff state, progress, next stage, decisions, remaining work, gates/blockers and validation freshness |

`specs/` artifacts are durable/reviewable Git content. `.work/` evidence and `.specify/feature.json` are local state; Security preserves authorized ticket state across attempts. Never put secrets, credentials or transient logs in committed specs. The project constitution is already populated at `.specify/memory/constitution.md`; do not regenerate it per ticket.

## Branch-independent state

1. Before any native skill, verify actual repo/branch/base/workspace against Intake and, in AISO, current trusted context. Git branch and feature directory are different identities.
2. New ticket: choose/record exactly one safe feature directory `specs/<KEY>-<slug>/` after checking existing artifacts. Pass `SPECIFY_FEATURE_DIRECTORY` explicitly to `$speckit-specify`. The native skill supports this override and writes `.specify/feature.json`; no numbered branch is needed. Do not use `create_new_feature.py` to choose an alternative directory on resume.
3. Set `SPECIFY_FEATURE_DIRECTORY` to the recorded directory in **every process** executing native helper commands. An environment variable set in a prior shell/tool call is not assumed to persist. Set `SPECIFY_INIT_DIR` to the verified repo root if needed; unset inherited pointers to other projects. The script's JSON `BRANCH`/`BRANCH_NAME` may be a feature identifier, not the actual Git branch; verify Git independently.
4. Resume: read Intake + checkpoint + native spec/plan/tasks; compare current HEAD, staged/unstaged/untracked ticket changes and prior validation source state. Require the recorded directory to exist. Compare `.specify/feature.json` and any environment override to it. A mismatch, missing native artifacts or source change needs reconciliation, not a fresh feature or a silent pointer overwrite. A checkpoint is working evidence, never authorization.
5. Reuse existing artifacts; native `setup_plan.py` preserves an existing plan. Run `python .specify/scripts/python/check_prerequisites.py --json --require-spec --require-tasks --include-tasks` before implementation/convergence. Rerun stale checks against the current source state.

No Git/agent-context/other extensions, presets or runtime events are enabled. Do not install them during ticket execution or run `specify workflow run`; `$ticket` invokes the native skills in the assigned runtime. This avoids a second orchestration path and unapproved Codex child sessions. New extension/hook configuration is a scope/policy change; do not silently execute it. In AISO, unexpected hooks/extensions/presets are a blocker until trusted baseline/capabilities are reconciled.

## Requirements and bounded iteration

The approved ticket/work package remains the authority. Native spec/plan/tasks refine it; their existence is not permission to redefine requirements, design or scope. Provide the accepted design and constraints to the native skills and verify their output against those inputs. Scope changes and material ambiguity go back to Human/Product.

Native Specify/Clarify may evaluate their built-in `checklists/requirements.md`. Custom `$speckit-checklist` artifacts are reviewer-owned; implementation only reads/reports their markers. Do not set reviewer checkboxes, fabricate a review verdict, or answer an outstanding human gate on the human's behalf. Block when a required decision/approval is missing; ticket authorization alone is not that decision.

Converge runs after native Implement and does not replace project validation or full-diff self-review. Apply appended scoped tasks through Implement, then validate/review again. Manual/Hybrid keep their stage gates; Auto keeps its maximum three Implement/Validate attempts. AISO stays within the trusted budget, with at most three local Implement/Validate/Converge cycles per execution and no automatic new execution; stop on external/setup blockers, unmet human gates or budget exhaustion. Product decides continuation/rework. Do not turn native workflow gate inputs into invented approvals.

For a legacy ticket, reconcile the old `01-plan.md` into one native spec/plan/tasks directory with its original authorized requirements and record the mapping before implementation. Preserve original approval/evidence and disclose any missing prerequisite. Do not pretend pre-migration native steps ran.
