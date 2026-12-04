"""Validate project feature state before invoking unchanged native Spec Kit helpers."""

from __future__ import annotations

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import sys


HELPERS = {
    "check_prerequisites": "check_prerequisites.py",
    "resolve_template": "resolve_template.py",
    "setup_plan": "setup_plan.py",
    "setup_tasks": "setup_tasks.py",
}


class FeatureStateError(ValueError):
    pass


def feature_path(raw: str, root: Path) -> Path:
    """Accept only a direct specs child, without traversal or filesystem redirection."""
    path = Path(raw)
    if not raw or ".." in path.parts or (path.drive and not path.is_absolute()):
        raise FeatureStateError("Feature directory must be a direct specs/<ticket> path.")
    if path.is_absolute():
        try:
            relative = path.relative_to(root)
        except ValueError as exc:
            raise FeatureStateError("Feature directory is outside this repository.") from exc
    else:
        relative = path
    if (
        len(relative.parts) != 2
        or relative.parts[0] != "specs"
        or not re.fullmatch(r"[A-Za-z0-9][A-Za-z0-9._-]*", relative.parts[1])
    ):
        raise FeatureStateError("Feature directory must be a direct specs/<ticket> path.")
    candidate = root / relative
    if (root / "specs").exists() and not (root / "specs").is_dir():
        raise FeatureStateError("The specs parent is not a directory.")
    if candidate.resolve() != candidate:
        raise FeatureStateError("Feature directory must not follow a symlink or junction.")
    if candidate.exists() and not candidate.is_dir():
        raise FeatureStateError("Feature directory is not a directory.")
    # Native skills also write nested artifacts such as checklists/requirements.md.
    # Inspect each entry before descending; never follow a link while scanning.
    pending = [candidate] if candidate.is_dir() else []
    while pending:
        for entry in pending.pop().iterdir():
            if entry.resolve() != entry:
                raise FeatureStateError("Feature artifacts must not follow a symlink or junction.")
            if entry.is_dir():
                pending.append(entry)
    return candidate


def checked_environment(root: Path, expected: str) -> tuple[Path, dict[str, str]]:
    """Check every pointer before the native helper can persist state or write artifacts."""
    target = feature_path(expected, root)
    init_dir = os.environ.get("SPECIFY_INIT_DIR")
    if init_dir and Path(init_dir).resolve() != root:
        raise FeatureStateError("SPECIFY_INIT_DIR conflicts with this repository.")
    override = os.environ.get("SPECIFY_FEATURE_DIRECTORY")
    if override and feature_path(override, root) != target:
        raise FeatureStateError("Feature override conflicts with the recorded feature; reconcile first.")

    specify = root / ".specify"
    pointer = specify / "feature.json"
    if specify.resolve() != specify or pointer.resolve() != pointer:
        raise FeatureStateError("Spec Kit state must not follow a symlink or junction.")
    if pointer.exists():
        try:
            state = json.loads(pointer.read_text(encoding="utf-8"))
        except (OSError, UnicodeError, json.JSONDecodeError) as exc:
            raise FeatureStateError("Cannot read feature.json; reconcile state before proceeding.") from exc
        stored = state.get("feature_directory") if isinstance(state, dict) else None
        if not isinstance(stored, str) or not stored:
            raise FeatureStateError("feature.json has no valid feature_directory.")
        if feature_path(stored, root) != target:
            raise FeatureStateError("Persisted feature conflicts with the recorded feature; reconcile first.")

    env = dict(os.environ)
    env["SPECIFY_INIT_DIR"] = str(root)
    env["SPECIFY_FEATURE_DIRECTORY"] = target.relative_to(root).as_posix()
    # A legacy inherited feature name must not label this ticket's artifacts.
    env.pop("SPECIFY_FEATURE", None)
    return target, env


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--feature-dir", required=True, help="Exact directory recorded in ticket context/checkpoint")
    parser.add_argument("helper", choices=["check", *HELPERS])
    parser.add_argument("native_args", nargs=argparse.REMAINDER)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[4]
    try:
        target, env = checked_environment(root, args.feature_dir)
        if args.helper == "check":
            if args.native_args:
                raise FeatureStateError("The check command accepts no native helper arguments.")
            print(json.dumps({"FEATURE_DIR": str(target), "FEATURE_DIRECTORY": target.relative_to(root).as_posix()}))
            return 0
        script = root / ".specify" / "scripts" / "python" / HELPERS[args.helper]
        if not script.is_file() or script.resolve() != script:
            raise FeatureStateError("The expected native helper is missing or redirected.")
    except (FeatureStateError, OSError, RuntimeError) as exc:
        print(f"Spec Kit feature guard: {exc}", file=sys.stderr)
        return 2
    return subprocess.run([sys.executable, "-S", str(script), *args.native_args], cwd=root, env=env).returncode


if __name__ == "__main__":
    raise SystemExit(main())
