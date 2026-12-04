# Speakflow Spec Kit baseline

Official source: [github/spec-kit v1.4.7](https://github.com/github/spec-kit/tree/v1.4.7), commit `d368e78c2a790f0312b09ec599edde34404a1b1d`, released 2026-12-02. [upstream.json](upstream.json) records acquisition/scaffold hashes and setup. The archive hash covers raw bytes; native file hashes normalize CRLF to LF so Windows/Linux Git checkouts preserve content verification. License: [UPSTREAM_LICENSE](UPSTREAM_LICENSE). Native skills/templates/scripts are unchanged; `memory/constitution.md` replaces the scaffold's constitution template with project rules.

## Setup and use

Maintainer setup used Python 3.12.0, uv, Codex CLI 0.173.0 and an ignored virtual environment. The exact-commit source archive was inspected, built and installed as specify-cli 1.4.7. To reproduce in an authorized setup environment, outside AISO ticket execution:

```text
uv tool install specify-cli --from git+https://github.com/github/spec-kit.git@d368e78c2a790f0312b09ec599edde34404a1b1d
specify version
specify init --here --force --non-interactive --integration codex --script py --integration-options="--skills --events false"
```

Run init in a disposable directory and review before transferring the scaffold; never blindly overwrite constitution/local rules. Source/scaffold pins are not a cross-platform Python dependency lock. Actual setup evidence is Windows, not VM evidence. Offline setup may prebuild reviewed wheels for the target; ticket execution must not acquire unrestricted tools/packages online.

Generated skills, scripts, templates, integration metadata and native workflow definition are committed. An approved fresh clone needs no Spec Kit download/scaffolding. On the no-extension/no-preset path, native Python helpers use standard-library/core template resolution without an installed CLI. Provide Python 3.11+ as `python` on PATH (including Ubuntu) and the ticket toolchain. Upstream PowerShell fallback is retained, but Python is configured. CLI is for maintainer setup/upgrades, not ordinary SDD steps.

Codex chat syntax: **`$speckit-specify`**, `$speckit-plan`, `$speckit-tasks`, `$speckit-implement`, `$speckit-converge`. These are skills, not terminal commands. `$ticket <KEY>` remains the entry; stages follow native skills in the assigned runtime. Do not use `specify workflow run` to launch another agent or fabricate human gate inputs. Upstream YAML is retained for provenance, not an alternative entrypoint.

No extensions/presets are installed; Codex events are disabled (`--events false`), so setup created no `.codex/config.toml`. Optional Git extension is absent: core Spec Kit does not create Git branches. Feature identity uses `SPECIFY_FEATURE_DIRECTORY`/`.specify/feature.json`, independently of Git. Setup neither configures MCP nor authorizes publication.

See [artifact/resume mapping](../.agents/skills/ticket/references/speckit.md) and [AISO authority](../.agents/skills/ticket/references/aiso.md). Keep `.work/`, `.specify/feature.json`, bytecode, dependencies, credentials and logs untracked; durable `specs/` artifacts are reviewed Git content. AISO admission/enforcement remain external and blocked without actual trusted capabilities.

All ticket helper calls use the project's [guarded runner](../.agents/skills/ticket/scripts/run_speckit.py), replacing bare helper commands in the upstream skills. Run its `--feature-dir specs/<KEY>-<slug> check` before any native skill writes, then dispatch `setup_plan`, `setup_tasks`, `resolve_template` or `check_prerequisites` through the same runner. It rejects conflicting persisted/inherited pointers, unsafe paths and symlink/junction redirection before invoking unchanged native code. It is a project state guard, not Security authorization/enforcement. Full commands and reconciliation rules are in the mapping above.

## Reproducible checks

```text
python -m unittest discover -s .specify/tests -v
```

Tests create disposable repos and exercise the guarded project entry plus real native helpers for templates, prerequisites, branch preservation and same-feature resume; they verify conflicting/unsafe state is rejected without mutation and scaffold hashes remain unchanged. Raw-native tests also document upstream behavior independently of the project guard. Tests do not call providers, controlled MCP, GitHub writes, Ubuntu VM or production. Separately forward-test skill admission/approval/refusal decisions; project instructions are not Security enforcement.

Backend checks remain, from `backend/`: restore, Release build `--no-restore`, test `--no-build`, plus `git diff --check`, preserving raw counts/exit codes. Frontend/UI/SQL/live-AI checks apply when scoped. Missing VM/tool/remote capabilities remain blocked; mocks cannot become live acceptance evidence.
