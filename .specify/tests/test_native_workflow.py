"""Real native-helper checks in disposable repositories; no provider or remote Git."""

from __future__ import annotations

import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]


def native_digest(content: bytes) -> str:
    """Git checkouts may change CRLF/LF without changing native content."""
    return hashlib.sha256(content.replace(b"\r\n", b"\n")).hexdigest()


class NativeWorkflowTests(unittest.TestCase):
    def setUp(self) -> None:
        self.temp = tempfile.TemporaryDirectory(prefix="speakflow-speckit-")
        self.addCleanup(self.temp.cleanup)
        self.repo = Path(self.temp.name)
        shutil.copytree(
            ROOT / ".specify", self.repo / ".specify",
            ignore=shutil.ignore_patterns("tests", "__pycache__", "*.pyc"),
        )
        subprocess.run(
            ["git", "init", "-q", "-b", "feature/assigned-ticket"],
            cwd=self.repo, check=True, capture_output=True,
        )
        self.env = {
            key: value for key, value in os.environ.items()
            if not key.startswith(("SPECIFY_", "SPECKIT_"))
        }
        self.env["PYTHONIOENCODING"] = "utf-8"

    def helper(self, name: str, *args: str, feature: str | None = None):
        env = dict(self.env)
        if feature is not None:
            env["SPECIFY_FEATURE_DIRECTORY"] = feature
        # -S excludes site-packages, proving this configured path needs no CLI/PyYAML.
        return subprocess.run(
            [sys.executable, "-S", str(self.repo / ".specify/scripts/python" / name), *args],
            cwd=self.repo, env=env, capture_output=True, text=True,
            encoding="utf-8", timeout=15,
        )

    def branch(self) -> str:
        return subprocess.check_output(
            ["git", "symbolic-ref", "--short", "HEAD"],
            cwd=self.repo, text=True, encoding="utf-8",
        ).strip()

    def test_missing_feature_stops_instead_of_using_git_branch(self):
        result = self.helper("check_prerequisites.py", "--json", "--require-spec")
        self.assertNotEqual(0, result.returncode)
        self.assertIn("Feature directory not found", result.stderr)
        self.assertFalse((self.repo / "specs").exists())
        self.assertEqual("feature/assigned-ticket", self.branch())

    def test_explicit_feature_and_fresh_process_resume_preserve_plan_and_branch(self):
        feature = "specs/T102-note"
        directory = self.repo / feature
        directory.mkdir(parents=True)
        (directory / "spec.md").write_text("# Approved synthetic requirement\n", encoding="utf-8")
        result = self.helper("setup_plan.py", "--json", feature=feature)
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual(str(directory), json.loads(result.stdout)["FEATURE_DIR"])
        original_plan = b"# Accepted synthetic design\nDo not overwrite on resume.\n"
        (directory / "plan.md").write_bytes(original_plan)
        (directory / "tasks.md").write_text("- [ ] T001 Synthetic task\n", encoding="utf-8")
        # The second process has no feature override and resolves the persisted pointer.
        resumed = self.helper("setup_plan.py", "--json")
        self.assertEqual(0, resumed.returncode, resumed.stderr)
        self.assertEqual(original_plan, (directory / "plan.md").read_bytes())
        prerequisites = self.helper(
            "check_prerequisites.py", "--json", "--require-spec", "--require-tasks", "--include-tasks",
        )
        self.assertEqual(0, prerequisites.returncode, prerequisites.stderr)
        self.assertEqual(str(directory), json.loads(prerequisites.stdout)["FEATURE_DIR"])
        self.assertEqual(feature, json.loads((self.repo / ".specify/feature.json").read_text())["feature_directory"])
        self.assertEqual("feature/assigned-ticket", self.branch())

    def test_feature_scaffolding_creates_directory_without_rebranch_or_remote(self):
        result = self.helper(
            "create_new_feature.py", "--json", "--number", "91", "--short-name", "smoke", "Synthetic fixture",
        )
        self.assertEqual(0, result.returncode, result.stderr)
        payload = json.loads(result.stdout)
        self.assertTrue(Path(payload["SPEC_FILE"]).is_file())
        self.assertEqual("091-smoke", payload["BRANCH_NAME"])
        self.assertEqual("feature/assigned-ticket", self.branch())
        self.assertEqual("", subprocess.check_output(["git", "remote"], cwd=self.repo, text=True))

    def test_tasks_setup_requires_spec_and_plan_and_resolves_native_template(self):
        feature = "specs/T104-smoke"
        directory = self.repo / feature
        missing = self.helper("setup_tasks.py", "--json", feature=feature)
        self.assertNotEqual(0, missing.returncode)
        self.assertIn("plan.md not found", missing.stderr)
        plan = self.helper("setup_plan.py", "--json", feature=feature)
        self.assertEqual(0, plan.returncode, plan.stderr)
        missing_spec = self.helper("setup_tasks.py", "--json", feature=feature)
        self.assertNotEqual(0, missing_spec.returncode)
        self.assertIn("spec.md not found", missing_spec.stderr)
        (directory / "spec.md").write_text("# Synthetic requirement\n", encoding="utf-8")
        result = self.helper("setup_tasks.py", "--json", feature=feature)
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual(
            (self.repo / ".specify/templates/tasks-template.md").read_text(encoding="utf-8"),
            json.loads(result.stdout)["TASKS_TEMPLATE_CONTENT"],
        )
        missing_tasks = self.helper("check_prerequisites.py", "--json", "--require-tasks", feature=feature)
        self.assertNotEqual(0, missing_tasks.returncode)
        self.assertIn("tasks.md not found", missing_tasks.stderr)

    def test_malformed_pointer_does_not_silently_choose_a_new_feature(self):
        (self.repo / ".specify/feature.json").write_text("not JSON", encoding="utf-8")
        result = self.helper("setup_plan.py", "--json")
        self.assertNotEqual(0, result.returncode)
        self.assertFalse((self.repo / "specs").exists())
        self.assertEqual("feature/assigned-ticket", self.branch())


class NativeProvenanceTests(unittest.TestCase):
    def test_native_digest_accepts_git_line_endings_but_detects_content_changes(self):
        self.assertEqual(native_digest(b"native\ncontent\n"), native_digest(b"native\r\ncontent\r\n"))
        self.assertNotEqual(native_digest(b"native\ncontent\n"), native_digest(b"changed\ncontent\n"))

    def test_reviewed_native_scaffold_is_unchanged_except_project_constitution(self):
        provenance = json.loads((ROOT / ".specify/upstream.json").read_text(encoding="utf-8"))
        project_owned = set(provenance["project_owned_files"])
        for name, expected in provenance["native_files_sha256"].items():
            if name in project_owned:
                continue
            with self.subTest(path=name):
                self.assertEqual(expected, native_digest((ROOT / name).read_bytes()))


if __name__ == "__main__":
    unittest.main()
