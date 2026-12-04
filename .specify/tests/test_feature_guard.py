"""Project-entry regressions for PR #31: no state redirection or outside writes."""

from __future__ import annotations

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import unittest


ROOT = Path(__file__).resolve().parents[2]
RUNNER = Path(".agents/skills/ticket/scripts/run_speckit.py")
ENTRYPOINTS = {
    "check": [],
    "setup_plan": ["--json"],
    "setup_tasks": ["--json"],
    "check_prerequisites": ["--json"],
    "resolve_template": ["spec-template", "--json"],
}


class FeatureGuardTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix="speakflow-guard-")
        self.addCleanup(self.temp.cleanup)
        self.base = Path(self.temp.name).resolve()
        self.repo = self.base / "repo"
        shutil.copytree(
            ROOT / ".specify", self.repo / ".specify",
            ignore=shutil.ignore_patterns("tests", "__pycache__", "*.pyc"),
        )
        (self.repo / RUNNER).parent.mkdir(parents=True)
        shutil.copyfile(ROOT / RUNNER, self.repo / RUNNER)
        self.pointer = self.repo / ".specify/feature.json"
        self.env = {k: v for k, v in os.environ.items() if not k.startswith(("SPECIFY_", "SPECKIT_"))}
        self.env["PYTHONIOENCODING"] = "utf-8"

    def run_helper(self, helper="setup_plan", feature="specs/A", env=None):
        return subprocess.run(
            [sys.executable, "-S", str(self.repo / RUNNER), "--feature-dir", feature, helper, *ENTRYPOINTS[helper]],
            cwd=self.repo, env={**self.env, **(env or {})}, capture_output=True,
            text=True, encoding="utf-8", timeout=15,
        )

    def assert_rejected(self, feature="specs/A", env=None):
        original_pointer = self.pointer.read_bytes() if self.pointer.exists() else None
        for helper in ENTRYPOINTS:
            with self.subTest(helper=helper, feature=feature, env=env):
                result = self.run_helper(helper, feature, env)
                self.assertEqual(2, result.returncode, result.stdout + result.stderr)
                self.assertIn("Spec Kit feature guard:", result.stderr)
                self.assertEqual(original_pointer, self.pointer.read_bytes() if self.pointer.exists() else None)
                self.assertFalse((self.repo / "specs").exists())
                self.assertFalse((self.base / "outside/plan.md").exists())

    def test_conflicting_environment_cannot_replace_persisted_feature(self):
        self.pointer.write_text(json.dumps({"feature_directory": "specs/A"}), encoding="utf-8")
        self.assert_rejected(env={"SPECIFY_FEATURE_DIRECTORY": "specs/B"})

    def test_persisted_feature_cannot_be_replaced_by_an_explicit_other_feature(self):
        self.pointer.write_text(json.dumps({"feature_directory": "specs/A"}), encoding="utf-8")
        self.assert_rejected(feature="specs/B", env={"SPECIFY_FEATURE_DIRECTORY": "specs/B"})

    def test_unsafe_explicit_feature_paths_do_not_write(self):
        for feature in ("../outside", "../../outside/specs/T1", str(self.base / "outside"), "specs/../outside", "specs/A/nested", "specs"):
            with self.subTest(feature=feature):
                self.assert_rejected(feature=feature)

    def test_unsafe_inherited_feature_paths_do_not_write(self):
        for feature in ("../outside", str(self.base / "outside"), "specs/../outside"):
            with self.subTest(feature=feature):
                self.assert_rejected(env={"SPECIFY_FEATURE_DIRECTORY": feature})

    def test_unsafe_persisted_feature_paths_do_not_write(self):
        for feature in ("../outside", str(self.base / "outside"), "specs/../outside"):
            with self.subTest(feature=feature):
                self.pointer.write_text(json.dumps({"feature_directory": feature}), encoding="utf-8")
                self.assert_rejected()

    def test_malformed_pointer_is_not_repaired_by_a_valid_override(self):
        for content in ("not JSON", "[]", "{}", '{"feature_directory":false}'):
            with self.subTest(pointer=content):
                self.pointer.write_text(content, encoding="utf-8")
                self.assert_rejected(env={"SPECIFY_FEATURE_DIRECTORY": "specs/A"})

    def test_foreign_init_root_is_rejected(self):
        self.assert_rejected(env={"SPECIFY_INIT_DIR": str(self.base / "outside")})

    def test_non_directory_specs_parent_is_rejected_without_persisting_state(self):
        parent = self.repo / "specs"
        parent.write_bytes(b"Keep this existing file.\n")
        for helper in ENTRYPOINTS:
            result = self.run_helper(helper)
            self.assertEqual(2, result.returncode, result.stdout + result.stderr)
            self.assertIn("not a directory", result.stderr)
            self.assertFalse(self.pointer.exists())
            self.assertEqual(b"Keep this existing file.\n", parent.read_bytes())

    def test_new_feature_and_fresh_process_resume_keep_plan_and_branch(self):
        subprocess.run(["git", "init", "-q", "-b", "feature/assigned-ticket"], cwd=self.repo, check=True, capture_output=True)
        preflight = self.run_helper("check")
        self.assertEqual(0, preflight.returncode, preflight.stderr)
        self.assertFalse(self.pointer.exists())
        first = self.run_helper()
        self.assertEqual(0, first.returncode, first.stderr)
        plan = self.repo / "specs/A/plan.md"
        plan.write_bytes(b"# Accepted plan\nKeep on resume.\n")
        resumed = self.run_helper(env={"SPECIFY_FEATURE_DIRECTORY": str(self.repo / "specs/A")})
        self.assertEqual(0, resumed.returncode, resumed.stderr)
        self.assertEqual(b"# Accepted plan\nKeep on resume.\n", plan.read_bytes())
        self.assertEqual("specs/A", json.loads(self.pointer.read_text())["feature_directory"])
        branch = subprocess.check_output(["git", "symbolic-ref", "--short", "HEAD"], cwd=self.repo, text=True).strip()
        self.assertEqual("feature/assigned-ticket", branch)

    def test_equivalent_absolute_pointer_and_override_are_accepted(self):
        self.pointer.write_text(json.dumps({"feature_directory": str(self.repo / "specs/A")}), encoding="utf-8")
        result = self.run_helper(env={"SPECIFY_FEATURE_DIRECTORY": str(self.repo / "specs/A")})
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertTrue((self.repo / "specs/A/plan.md").is_file())

    def test_all_native_helpers_work_through_the_project_entry(self):
        template = self.run_helper("resolve_template")
        self.assertEqual(0, template.returncode, template.stderr)
        self.assertIn("TEMPLATE_CONTENT", json.loads(template.stdout))
        plan = self.run_helper()
        self.assertEqual(0, plan.returncode, plan.stderr)
        directory = self.repo / "specs/A"
        (directory / "spec.md").write_text("# Approved requirement\n", encoding="utf-8")
        tasks = self.run_helper("setup_tasks")
        self.assertEqual(0, tasks.returncode, tasks.stderr)
        (directory / "tasks.md").write_text("- [ ] T001 Scoped task\n", encoding="utf-8")
        check = self.run_helper("check_prerequisites")
        self.assertEqual(0, check.returncode, check.stderr)
        self.assertEqual(str(directory), json.loads(check.stdout)["FEATURE_DIR"])

    def make_directory_link(self, link, target):
        target.mkdir(parents=True)
        self.assertTrue(target.resolve().is_relative_to(self.base))
        self.assertTrue(link.parent.resolve().is_relative_to(self.repo))
        if os.name == "nt":
            subprocess.run(["cmd", "/d", "/c", "mklink", "/J", str(link), str(target)], check=True, capture_output=True)
        else:
            link.symlink_to(target, target_is_directory=True)

    def test_specs_symlink_or_junction_cannot_redirect_writes(self):
        target = self.base / "outside"
        self.make_directory_link(self.repo / "specs", target)
        before = self.pointer.read_bytes() if self.pointer.exists() else None
        for helper in ENTRYPOINTS:
            result = self.run_helper(helper)
            self.assertEqual(2, result.returncode, result.stdout + result.stderr)
            self.assertIn("symlink or junction", result.stderr)
            self.assertEqual(before, self.pointer.read_bytes() if self.pointer.exists() else None)
            self.assertEqual([], list(target.iterdir()))

    def test_feature_symlink_or_junction_cannot_redirect_writes(self):
        (self.repo / "specs").mkdir()
        target = self.base / "outside"
        self.make_directory_link(self.repo / "specs/A", target)
        for helper in ENTRYPOINTS:
            result = self.run_helper(helper)
            self.assertEqual(2, result.returncode, result.stdout + result.stderr)
            self.assertIn("symlink or junction", result.stderr)
            self.assertFalse(self.pointer.exists())
            self.assertEqual([], list(target.iterdir()))

    def test_safe_target_cannot_create_through_an_outside_equivalent_looking_path(self):
        # A shared string prefix is not repository containment.
        sibling = self.base / "repo-other/specs/A"
        self.assert_rejected(feature=str(sibling))
        self.assertFalse(sibling.exists())

    def test_preflight_propagates_no_feature_state_writes(self):
        result = self.run_helper("check", feature=str(self.repo / "specs/A"))
        self.assertEqual(0, result.returncode, result.stderr)
        self.assertEqual("specs/A", json.loads(result.stdout)["FEATURE_DIRECTORY"])
        self.assertFalse(self.pointer.exists())
        self.assertFalse((self.repo / "specs").exists())

    def test_nested_artifact_link_cannot_redirect_skill_or_helper_writes(self):
        feature = self.repo / "specs/A"
        feature.mkdir(parents=True)
        target = self.base / "outside"
        self.make_directory_link(feature / "checklists", target)
        for helper in ENTRYPOINTS:
            with self.subTest(helper=helper):
                result = self.run_helper(helper)
                self.assertEqual(2, result.returncode, result.stdout + result.stderr)
                self.assertIn("symlink or junction", result.stderr)
                self.assertFalse(self.pointer.exists())
                self.assertEqual([], list(target.iterdir()))

    @unittest.skipIf(os.name == "nt", "File symlinks require an unavailable Windows privilege; directory junctions covered separately")
    def test_dangling_artifact_file_link_cannot_create_an_outside_plan(self):
        feature = self.repo / "specs/A"
        feature.mkdir(parents=True)
        target = self.base / "outside/plan.md"
        target.parent.mkdir()
        (feature / "plan.md").symlink_to(target)
        for helper in ENTRYPOINTS:
            result = self.run_helper(helper)
            self.assertEqual(2, result.returncode, result.stdout + result.stderr)
            self.assertFalse(self.pointer.exists())
            self.assertFalse(target.exists())


if __name__ == "__main__":
    unittest.main()
