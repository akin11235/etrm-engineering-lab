#!/usr/bin/env python3
"""
Lesson tooling for the ETRM Engineering Lab. Python standard library only.

  python3 scripts/lesson_tools.py export lessons/008-late-meter-data OUT_DIR
      Builds the learner's starting repo in OUT_DIR: the reference system with the lesson's patch applied,
      cut down to an allowlist, with no history and none of the lesson's author/, tests/ or patch/.

  python3 scripts/lesson_tools.py package lessons/008-late-meter-data <out.zip> [--levels standard,guided]
      The learner's download: the export plus one commit of history, tagged lesson-start.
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
import zipfile
import xml.etree.ElementTree as ET
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent

# What goes into a learner's repo, besides the lesson's own folder. Everything else (docs, CI, author notes) stays out.
EXPORT_TOP_LEVEL = [
    "src", "tests", "fixtures", "global.json", "Directory.Build.props", "EngineeringLab.slnx",
    "docker-compose.yml", "dotnet-tools.json", ".editorconfig", ".gitignore",
]
LESSON_EXCLUDED_DIRS = ["author", "tests", "patch", "levels"]

LEARNER_README = """# ETRM Engineering Lab: {title}

Help levels in this download: **{levels}**

This is your starting repository. The lesson itself is a web page that your own copy of the app serves. First get it running.

## You need

- The **.NET 10 SDK** (`dotnet --version` should say 10.x)
- **Docker Desktop**, installed **and running** (on Windows and Mac, open it and wait until it says the engine is running)
- **git** (only for the save and restart commands)
- A browser

## Start

Open a terminal **in this folder**. You are in the right place when `ls` (or `dir`) shows `docker-compose.yml` and `README.md`. If you unzipped into a folder of your own, this is the folder inside it, named `{lesson_id}`. Every command in the lesson is run from here. Then run:

```bash
docker compose up -d --wait
dotnet run --project src/EngineeringLab.Api
```

The very first time you start the app on a new database, you will see a line starting `fail:` that mentions `__EFMigrationsHistory`. That is normal: the app looks for its list of applied changes before it has created it, then creates the tables. It has worked when you see `Now listening on: http://localhost:5254` and `Application started`.

Then open http://localhost:5254/ in a browser. The lesson starts on the Scenario tab. Stop the database with `docker compose down`.

## If it does not start

| What you see | What to do |
|---|---|
| `failed to connect to the docker API` or `cannot find the file specified` | Docker is not running. Open Docker Desktop, wait until it says the engine is running, then run the command again. |
| `port is already allocated` or `address already in use` on 5432 | You have your own PostgreSQL running. Stop it, or move the lab database: `LAB_DB_PORT=5433 docker compose up -d --wait` (PowerShell: `$env:LAB_DB_PORT=5433` first). Then tell the app the same port with `ConnectionStrings__Lab` (the Engineer tab shows the exact line). |
| `Failed to connect to 127.0.0.1:5432` / `Connection refused` when the app starts | The database is not listening. If an earlier `docker compose up` failed on a busy port, the container was left without its port. Run `docker compose down`, then `docker compose up -d --wait` again, and check that `docker compose ps` shows `5432->5432`. |
| `Failed to bind to address ... 5254: address already in use` | Another copy of the app is running. Stop it, or use another port: `dotnet run --project src/EngineeringLab.Api --urls http://localhost:5300` |
| `500 Internal Server Error` when you send the same file twice, after you started your code over | Your database still has the changes from your earlier attempt (the unique rule), but your code does not. Start again only clears rows. Run `docker compose down -v`, then `docker compose up -d --wait`, to get a database that matches the starting code. |
| `could not create unique index` | Your practice data holds two runs from one file. Clear it: `docker compose exec -T postgres psql -U engineeringlab -d engineeringlab -c "truncate settlement_runs, settlement_hours"` |

More fixes, and how to start your code over, are on the **Engineer** tab under **If something goes wrong** once the page is up.

When you think you are done, with your app running, check your work:

```bash
dotnet lessons/{lesson_id}/verify/verify.dll
```

Keep your work, and start over if you get stuck. Nothing is ever deleted:

```bash
dotnet tools/lesson.dll save        # keep a copy of your work so far
dotnet tools/lesson.dll restart     # keep your work, then give you a fresh starting point
dotnet tools/lesson.dll attempts    # list your attempts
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


STANDARD = "standard"


def available_levels(lesson_dir: Path) -> list[str]:
    """Standard always exists (it lives in the app). Other help levels live in lessons/<id>/levels/<name>/."""
    levels_dir = lesson_dir / "levels"
    others = sorted(p.name for p in levels_dir.iterdir() if p.is_dir()) if levels_dir.is_dir() else []
    return [STANDARD, *others]


def parse_levels(lesson_dir: Path, text: str) -> list[str]:
    """`--levels standard,guided`. Standard is always included. Unknown names are refused."""
    chosen = [name.strip() for name in text.split(",") if name.strip()]
    unknown = [name for name in chosen if name not in available_levels(lesson_dir)]
    if unknown:
        raise SystemExit(f"unknown level(s): {', '.join(unknown)}. Available: {', '.join(available_levels(lesson_dir))}")
    return [STANDARD, *[name for name in chosen if name != STANDARD]]


def build_export(tree: Path, lesson_rel: str, manifest: dict, out: Path, levels: list[str] | None = None) -> None:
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
    # Only the listed help levels ship. A level that is not listed is not in the download at all.
    levels = levels or [STANDARD]
    for level in levels:
        if level != STANDARD:
            shutil.copytree(tree / lesson_rel / "levels" / level, out / "src/EngineeringLab.Api/wwwroot/level" / level)
    publish_verifier(lesson_rel, manifest, out)
    run(["dotnet", "publish", "tools/lesson", "-c", "Release", "-o", str(out / "tools"), "-p:DebugType=none"], REPO, quiet=True)
    (out / "README.md").write_text(
        LEARNER_README.format(title=manifest["title"], lesson_id=manifest["id"], levels=", ".join(levels)), encoding="utf-8")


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
    if not (out / "tools" / "lesson.dll").exists():
        problems.append("tools/lesson.dll is missing")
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
    levels = parse_levels(lesson_dir, args.levels)
    lesson_rel = lesson_dir.relative_to(REPO).as_posix()
    manifest = load_manifest(lesson_dir)
    with tempfile.TemporaryDirectory(prefix="lab-start-") as tmp:
        tree = Path(tmp)
        copy_working_tree(tree)
        apply_start_patch(tree, lesson_dir)
        build_export(tree, lesson_rel, manifest, Path(args.out).resolve(), levels)
    problems = scan_for_spoilers(Path(args.out).resolve(), manifest, lesson_rel)
    if problems:
        print("The export is not clean:")
        for p in problems:
            print("  -", p)
        return 1
    print(f"Exported {manifest['id']} to {args.out}")
    return 0


def package_zip(tree: Path, lesson_rel: str, manifest: dict, zip_path: Path, levels: list[str] | None = None) -> None:
    """The learner's download: the exported starting repo plus a git history of one commit, tagged lesson-start."""
    with tempfile.TemporaryDirectory(prefix="lab-package-") as tmp:
        out = Path(tmp) / "workspace"
        build_export(tree, lesson_rel, manifest, out, levels)
        problems = scan_for_spoilers(out, manifest, lesson_rel)
        if problems:
            raise SystemExit("The export is not clean:\n  - " + "\n  - ".join(problems))
        identity = ["-c", "user.name=ETRM Engineering Lab", "-c", "user.email=lab@example.invalid"]
        run(["git", "init", "-q", "-b", "attempt-1"], out, quiet=True)
        run(["git", "add", "-A"], out, quiet=True)
        run(["git", *identity, "commit", "-q", "-m", f"Starting point: {manifest['title']}"], out, quiet=True)
        run(["git", "tag", "lesson-start"], out, quiet=True)
        zip_path.parent.mkdir(parents=True, exist_ok=True)
        if zip_path.exists():
            zip_path.unlink()
        with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED) as archive:
            for path in sorted(out.rglob("*")):
                if path.is_file():
                    archive.write(path, f"{manifest['id']}/{path.relative_to(out).as_posix()}")


def cmd_package(args: argparse.Namespace) -> int:
    lesson_dir = (REPO / args.lesson).resolve()
    levels = parse_levels(lesson_dir, args.levels)
    lesson_rel = lesson_dir.relative_to(REPO).as_posix()
    manifest = load_manifest(lesson_dir)
    with tempfile.TemporaryDirectory(prefix="lab-start-") as tmp:
        tree = Path(tmp)
        copy_working_tree(tree)
        apply_start_patch(tree, lesson_dir)
        package_zip(tree, lesson_rel, manifest, Path(args.out).resolve(), levels)
    print(f"Packaged {manifest['id']} to {args.out}")
    return 0


def check_workspace_commands(zip_path: Path, manifest: dict) -> list[str]:
    """Unzip the download and use the learner's commands on it. Needs no database."""
    failures: list[str] = []
    with tempfile.TemporaryDirectory(prefix="lab-learner-") as tmp:
        with zipfile.ZipFile(zip_path) as archive:
            archive.extractall(tmp)
        ws = Path(tmp) / manifest["id"]
        git = lambda *a: run(["git", *a], ws, check=False, quiet=True)
        lesson = lambda *a: run(["dotnet", "tools/lesson.dll", *a], ws, check=False, quiet=True)
        count = git("rev-list", "--count", "HEAD").stdout.strip()
        if count != "1":
            failures.append(f"workspace: expected 1 commit of history, found {count}")
        service = ws / "src/EngineeringLab.Application/Settlement/SettlementRunService.cs"
        original = service.read_text(encoding="utf-8")
        service.write_text(original + "\n// my change\n", encoding="utf-8")
        saved = lesson("save", "first try")
        if saved.returncode != 0 or "Saved on attempt-1" not in saved.stdout:
            failures.append(f"workspace: save did not work: {saved.stdout} {saved.stderr}")
        service.write_text(original + "\n// a second change, not yet saved\n", encoding="utf-8")
        (ws / "notes.txt").write_text("my notes", encoding="utf-8")
        restarted = lesson("restart")
        if restarted.returncode != 0:
            failures.append(f"workspace: restart failed: {restarted.stdout} {restarted.stderr}")
        if service.read_text(encoding="utf-8") != original:
            failures.append("workspace: restart did not restore the starting file")
        if (ws / "notes.txt").exists():
            failures.append("workspace: restart left the old attempt's new file behind")
        if git("branch", "--show-current").stdout.strip() != "attempt-2":
            failures.append("workspace: restart did not move to attempt-2")
        kept = git("show", "attempt-1:src/EngineeringLab.Application/Settlement/SettlementRunService.cs").stdout
        if "a second change, not yet saved" not in kept:
            failures.append("workspace: the earlier attempt did not keep the unsaved work")
        if "notes.txt" not in git("ls-tree", "-r", "--name-only", "attempt-1").stdout:
            failures.append("workspace: the earlier attempt lost a new file")
        listed = lesson("attempts").stdout
        if "attempt-1" not in listed or "* attempt-2" not in listed:
            failures.append(f"workspace: attempts listing is wrong: {listed}")
    return failures


def check_lesson_rail() -> list[str]:
    """The page's lesson rail (wwwroot/lessons.json) must match the curriculum doc and the lessons folder."""
    import re
    problems: list[str] = []
    rail = json.loads((REPO / "src/EngineeringLab.Api/wwwroot/lessons.json").read_text(encoding="utf-8"))
    doc = (REPO / "docs/02-curriculum.md").read_text(encoding="utf-8")
    expected: dict[int, tuple[int, str]] = {}
    part = 0
    for line in doc.splitlines():
        m = re.match(r"## Part (\d): ", line)
        if m:
            part = int(m[1])
            continue
        m = re.match(r"(\d+)\. \*\*(.+?)\.\*\*", line)
        if m and part and int(m[1]) <= 27:
            expected[int(m[1])] = (part, m[2])
    listed = {l["n"]: (p["part"], l["title"], l["status"]) for p in rail["parts"] for l in p["lessons"]}
    if {n: (a, b) for n, (a, b, _) in listed.items()} != expected:
        problems.append("lesson rail: lessons.json does not match docs/02-curriculum.md (numbers, parts or titles)")
    for n, (_, _, status) in listed.items():
        has_folder = any((REPO / "lessons").glob(f"{n:03d}-*"))
        if (status == "built") != has_folder:
            problems.append(f"lesson rail: lesson {n} is '{status}' but its lessons/ folder {'exists' if has_folder else 'is missing'}")
    return problems


def cmd_check(args: argparse.Namespace) -> int:
    lesson_dir = (REPO / args.lesson).resolve()
    lesson_rel = lesson_dir.relative_to(REPO).as_posix()
    manifest = load_manifest(lesson_dir)
    project = manifest["verification"]["project"]
    must_fail = set(manifest["verification"]["mustFailAtStart"])
    failures: list[str] = check_lesson_rail()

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
        levels = available_levels(lesson_dir)
        print(f"  help levels checked: {', '.join(levels)}")
        build_export(tree, lesson_rel, manifest, out, levels)
        problems = scan_for_spoilers(out, manifest, lesson_rel)
        for p in problems:
            print("  -", p)
        failures.extend(f"export: {p}" for p in problems)
        if not problems:
            print("  clean")
        default_out = Path(tmp) / "export-default"
        build_export(tree, lesson_rel, manifest, default_out)
        leaked = [name for name in levels if name != STANDARD and (default_out / "src/EngineeringLab.Api/wwwroot/level" / name).exists()]
        if leaked:
            failures.append(f"export: a download made without --levels contains {', '.join(leaked)}")
            print("  - the default download contains levels it should not:", ", ".join(leaked))
        else:
            print("  a download made without --levels holds Standard only")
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

        print("\n== 4. The learner's download: one commit of history, and save and restart never lose work ==")
        with tempfile.TemporaryDirectory(prefix="lab-zip-") as ztmp:
            zip_path = Path(ztmp) / "workspace.zip"
            package_zip(tree, lesson_rel, manifest, zip_path, levels)
            workspace_failures = check_workspace_commands(zip_path, manifest)
            failures.extend(workspace_failures)
            print("  " + ("save and restart work, and keep every attempt" if not workspace_failures else "problems found"))
            for f in workspace_failures:
                print("  -", f)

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
    exp.add_argument("--levels", default=STANDARD, help="comma list of help levels to include, e.g. standard,guided")
    exp.set_defaults(func=cmd_export)
    pkg = sub.add_parser("package")
    pkg.add_argument("lesson")
    pkg.add_argument("out")
    pkg.add_argument("--levels", default=STANDARD, help="comma list of help levels to include, e.g. standard,guided")
    pkg.set_defaults(func=cmd_package)
    chk = sub.add_parser("check")
    chk.add_argument("lesson")
    chk.add_argument("--skip-export-tests", action="store_true")
    chk.set_defaults(func=cmd_check)
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    sys.exit(main())
