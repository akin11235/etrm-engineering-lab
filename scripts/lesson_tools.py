#!/usr/bin/env python3
"""
Lesson tooling for the ETRM Engineering Lab. Python standard library only.

  python3 scripts/lesson_tools.py export lessons/008-late-meter-data OUT_DIR
      Builds the learner's starting repo in OUT_DIR: the reference system with the lesson's patch applied,
      cut down to an allowlist, with no history and none of the lesson's author/, tests/ or patch/.

  python3 scripts/lesson_tools.py check lessons/008-late-meter-data [--skip-export-tests]
      The red-green check. Runs the lesson's verification tests
        1. on the reference system: every test must pass (green);
        2. on the starting state (reference + patch): exactly the tests named in lesson.json must fail (red);
        3. then builds the export, checks that no author material or solution identifier is in it,
           and that the export itself builds and passes its own tests.
      Exits non-zero if anything is wrong.

Files are taken from the working tree (tracked, or untracked and not ignored), so the check can run before a commit.
"""
from __future__ import annotations

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent

# What goes into a learner's repo, besides the lesson's own folder. Everything else (docs, CI, author notes) stays out.
EXPORT_TOP_LEVEL = [
    "src", "tests", "fixtures", "global.json", "Directory.Build.props", "EngineeringLab.slnx",
    "docker-compose.yml", "dotnet-tools.json", ".editorconfig", ".gitignore",
]
LESSON_EXCLUDED_DIRS = ["author", "tests", "patch"]

LEARNER_README = """# ETRM Engineering Lab: {title}

This is your starting repository. Open `lessons/{lesson_id}/` for the lesson text and samples.

```bash
docker compose up -d --wait
dotnet run --project src/EngineeringLab.Api
```

Then open http://localhost:5254/ in a browser. Stop the database with `docker compose down`.

When you think you are done, with your app running, check your work:

```bash
dotnet lessons/{lesson_id}/verify/verify.dll
```
"""


def run(cmd: list[str], cwd: Path, check: bool = True, quiet: bool = False) -> subprocess.CompletedProcess:
    if not quiet:
        print(f"  $ {' '.join(cmd)}   (in {cwd})", flush=True)
    result = subprocess.run(cmd, cwd=cwd, text=True, capture_output=True)
    if check and result.returncode != 0:
        sys.stdout.write(result.stdout[-4000:])
        sys.stderr.write(result.stderr[-4000:])
        raise SystemExit(f"command failed ({result.returncode}): {' '.join(cmd)}")
    return result


def working_tree_files() -> list[str]:
    out = run(["git", "ls-files", "-z", "--cached", "--others", "--exclude-standard"], REPO, quiet=True).stdout
    return [p for p in out.split("\0") if p and (REPO / p).is_file()]


def copy_working_tree(dest: Path) -> None:
    for rel in working_tree_files():
        target = dest / rel
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(REPO / rel, target)


def load_manifest(lesson_dir: Path) -> dict:
    return json.loads((lesson_dir / "author" / "lesson.json").read_text(encoding="utf-8"))


def apply_start_patch(tree: Path, lesson_dir: Path) -> None:
    patch = lesson_dir / "patch" / "start-state.patch"
    run(["git", "apply", "--whitespace=nowarn", str(patch)], tree)


def build_export(tree: Path, lesson_rel: str, manifest: dict, out: Path) -> None:
    """Copy the allowlisted parts of `tree` (already in its starting state) into `out`."""
    if out.exists():
        shutil.rmtree(out)
    out.mkdir(parents=True)
    for name in EXPORT_TOP_LEVEL:
        source = tree / name
        if source.is_dir():
            shutil.copytree(source, out / name, ignore=shutil.ignore_patterns("bin", "obj"))
        elif source.is_file():
            shutil.copy2(source, out / name)
    lesson_src = tree / lesson_rel
    lesson_out = out / lesson_rel
    shutil.copytree(lesson_src, lesson_out, ignore=shutil.ignore_patterns(*LESSON_EXCLUDED_DIRS))
    # The solution file must not list the lesson's verification tests, which are not in the export.
    slnx = out / "EngineeringLab.slnx"
    document = ET.parse(slnx)
    root = document.getroot()
    for folder in list(root.findall("Folder")):
        if folder.get("Name") == "/lessons/":
            root.remove(folder)
    ET.indent(document)
    document.write(slnx, encoding="utf-8")
    publish_verifier(lesson_rel, manifest, out)
    (out / "README.md").write_text(LEARNER_README.format(title=manifest["title"], lesson_id=manifest["id"]), encoding="utf-8")


def publish_verifier(lesson_rel: str, manifest: dict, out: Path) -> None:
    """Build the lesson's checks as a program the learner runs against their own app. Only the built output is exported."""
    checks = (REPO / manifest["verification"]["project"]).resolve()
    run(
        ["dotnet", "publish", "tools/verify", "-c", "Release", "-o", str(out / lesson_rel / "verify"),
         "-p:ShipBuild=true", "-p:DebugType=none", f"-p:LessonTestsProject={checks}"],
        REPO, quiet=True,
    )


# Nothing from the app itself may sit beside the compiled checks, or the learner could read the solution.
VERIFIER_FORBIDDEN_PREFIXES = ("EngineeringLab.", "Npgsql", "Testcontainers", "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore")


def scan_for_spoilers(out: Path, manifest: dict, lesson_rel: str) -> list[str]:
    problems: list[str] = []
    for excluded in LESSON_EXCLUDED_DIRS:
        if (out / lesson_rel / excluded).exists():
            problems.append(f"{lesson_rel}/{excluded} is in the export")
    for forbidden in ["docs", "CLAUDE.md", ".github"]:
        if (out / forbidden).exists():
            problems.append(f"{forbidden} is in the export")
    if (out / ".git").exists():
        problems.append("the export has git history")
    verify_dir = out / lesson_rel / "verify"
    if not (verify_dir / "verify.dll").exists():
        problems.append(f"{lesson_rel}/verify/verify.dll is missing")
    if verify_dir.exists():
        for path in verify_dir.iterdir():
            if path.name.startswith(VERIFIER_FORBIDDEN_PREFIXES) or path.suffix == ".pdb":
                problems.append(f"{lesson_rel}/verify/{path.name} must not be shipped")
    terms = [t.lower() for t in manifest["spoilerTerms"]]
    for path in out.rglob("*"):
        if not path.is_file() or any(part in ("bin", "obj") for part in path.parts):
            continue
        try:
            text = path.read_text(encoding="utf-8").lower()
        except (UnicodeDecodeError, OSError):
            continue
        for term in terms:
            if term in text:
                problems.append(f"'{term}' found in {path.relative_to(out)}")
    return problems


def run_tests(tree: Path, project: str, label: str) -> dict[str, str]:
    """Runs a test project and returns {short test name: outcome}."""
    results_dir = Path(tempfile.mkdtemp(prefix="trx-"))
    run(["dotnet", "test", project, "--logger", "trx;LogFileName=result.trx", "--results-directory", str(results_dir)],
        tree, check=False)
    trx = results_dir / "result.trx"
    if not trx.exists():
        raise SystemExit(f"{label}: the tests did not produce a result file (did the build fail?)")
    ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    outcomes = {}
    for result in ET.parse(trx).getroot().iterfind(".//t:UnitTestResult", ns):
        outcomes[result.attrib["testName"].split(".")[-1]] = result.attrib["outcome"]
    shutil.rmtree(results_dir, ignore_errors=True)
    return outcomes


def cmd_export(args: argparse.Namespace) -> int:
    lesson_dir = (REPO / args.lesson).resolve()
    lesson_rel = lesson_dir.relative_to(REPO).as_posix()
    manifest = load_manifest(lesson_dir)
    with tempfile.TemporaryDirectory(prefix="lab-start-") as tmp:
        tree = Path(tmp)
        copy_working_tree(tree)
        apply_start_patch(tree, lesson_dir)
        build_export(tree, lesson_rel, manifest, Path(args.out).resolve())
    problems = scan_for_spoilers(Path(args.out).resolve(), manifest, lesson_rel)
    if problems:
        print("The export is not clean:")
        for p in problems:
            print("  -", p)
        return 1
    print(f"Exported {manifest['id']} to {args.out}")
    return 0


def cmd_check(args: argparse.Namespace) -> int:
    lesson_dir = (REPO / args.lesson).resolve()
    lesson_rel = lesson_dir.relative_to(REPO).as_posix()
    manifest = load_manifest(lesson_dir)
    project = manifest["verification"]["project"]
    must_fail = set(manifest["verification"]["mustFailAtStart"])
    failures: list[str] = []

    print("\n== 1. Green: the reference system passes every verification test ==")
    reference = run_tests(REPO, project, "reference")
    bad = sorted(n for n, o in reference.items() if o != "Passed")
    print(f"  {len(reference)} tests, {len(bad)} not passing")
    if not reference:
        failures.append("reference: no tests ran")
    if bad:
        failures.append(f"reference: these should pass but do not: {', '.join(bad)}")
    missing = sorted(must_fail - set(reference))
    if missing:
        failures.append(f"lesson.json names tests that do not exist: {', '.join(missing)}")

    with tempfile.TemporaryDirectory(prefix="lab-start-") as tmp:
        tree = Path(tmp) / "start"
        tree.mkdir()
        copy_working_tree(tree)
        apply_start_patch(tree, lesson_dir)

        print("\n== 2. Red: on the starting state, exactly the lesson's tests fail ==")
        start = run_tests(tree, project, "start state")
        failing = {n for n, o in start.items() if o != "Passed"}
        print(f"  {len(start)} tests, {len(failing)} failing: {', '.join(sorted(failing)) or 'none'}")
        if failing != must_fail:
            if must_fail - failing:
                failures.append(f"start state: these should fail but pass: {', '.join(sorted(must_fail - failing))}")
            if failing - must_fail:
                failures.append(f"start state: these should pass but fail: {', '.join(sorted(failing - must_fail))}")

        print("\n== 3. Export: no author material, no solution, and it builds ==")
        out = Path(tmp) / "export"
        build_export(tree, lesson_rel, manifest, out)
        problems = scan_for_spoilers(out, manifest, lesson_rel)
        for p in problems:
            print("  -", p)
        failures.extend(f"export: {p}" for p in problems)
        if not problems:
            print("  clean")
        build = run(["dotnet", "build", "EngineeringLab.slnx"], out, check=False)
        if build.returncode != 0:
            sys.stdout.write(build.stdout[-3000:])
            failures.append("export: does not build")
        elif not args.skip_export_tests:
            tested = run(["dotnet", "test", "EngineeringLab.slnx", "--no-build"], out, check=False)
            if tested.returncode != 0:
                sys.stdout.write(tested.stdout[-3000:])
                failures.append("export: its own tests do not pass")
            else:
                print("  the export builds and its own tests pass")

    print()
    if failures:
        print("RED-GREEN CHECK FAILED")
        for f in failures:
            print("  -", f)
        return 1
    print("Red-green check passed.")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)
    exp = sub.add_parser("export")
    exp.add_argument("lesson")
    exp.add_argument("out")
    exp.set_defaults(func=cmd_export)
    chk = sub.add_parser("check")
    chk.add_argument("lesson")
    chk.add_argument("--skip-export-tests", action="store_true")
    chk.set_defaults(func=cmd_check)
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    sys.exit(main())
