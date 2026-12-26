#!/usr/bin/env python3
"""Run the lab the way a student gets it, without touching your own (admin) setup.

  python3 scripts/student-mode.py            build the lesson zip, unpack it, start its database and app
  python3 scripts/student-mode.py stop       stop it and delete everything it made

The student copy is the lesson zip: the finished system with the lesson's fix removed, so the bug is present.
It lives in its own folder, with its own Docker project, database port and app port, so it cannot clash with
the repo you work in (database 55432, app 5254) or with a PostgreSQL you already run.
"""
import os
import shutil
import socket
import subprocess
import sys
import zipfile
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
LESSON = os.environ.get("STUDENT_LESSON", "008-late-meter-data")
FOLDER = Path(os.environ.get("STUDENT_DIR", "/tmp/lab-student"))
DB_PORT = os.environ.get("STUDENT_DB_PORT", "55442")
APP_PORT = os.environ.get("STUDENT_APP_PORT", "5300")
PROJECT = os.environ.get("STUDENT_PROJECT", "lab-student")


def compose_env() -> dict:
    return {**os.environ, "COMPOSE_PROJECT_NAME": PROJECT, "LAB_DB_PORT": DB_PORT}


def in_use(port: str) -> bool:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as s:
        return s.connect_ex(("127.0.0.1", int(port))) == 0


def stop() -> None:
    if in_use(APP_PORT):
        sys.exit(f"The student app is still running on port {APP_PORT}. Press Ctrl+C in its terminal first. Nothing was deleted.")
    if (FOLDER / "docker-compose.yml").exists():
        subprocess.run(["docker", "compose", "down", "-v"], cwd=FOLDER, env=compose_env(), check=False)
    shutil.rmtree(FOLDER, ignore_errors=True)
    print(f"Stopped the student copy and deleted {FOLDER}.")


def start() -> None:
    if in_use(APP_PORT):
        sys.exit(f"Port {APP_PORT} is already in use, so a student copy is probably running. "
                 "Stop it first (Ctrl+C in its terminal), then run this again. Nothing was changed.")
    zip_path = REPO / "dist" / f"lesson-{LESSON}.zip"
    print("Building the lesson zip (this is the download a student gets)...")
    subprocess.run([sys.executable, str(REPO / "scripts" / "lesson_tools.py"), "package", f"lessons/{LESSON}", str(zip_path)],
                   cwd=REPO, check=True)

    if FOLDER.exists():
        stop()
    FOLDER.mkdir(parents=True)
    with zipfile.ZipFile(zip_path) as z:
        z.extractall(FOLDER)
    # The zip may hold everything in one top folder; use it when it does.
    root = FOLDER
    entries = [p for p in FOLDER.iterdir()]
    if len(entries) == 1 and entries[0].is_dir() and not (FOLDER / "docker-compose.yml").exists():
        root = entries[0]

    print(f"Starting the student database on port {DB_PORT}...")
    subprocess.run(["docker", "compose", "up", "-d", "--wait"], cwd=root, env=compose_env(), check=True)

    connection = f"Host=localhost;Port={DB_PORT};Database=engineeringlab;Username=engineeringlab;Password=engineeringlab"
    env = {**os.environ, "ASPNETCORE_ENVIRONMENT": "Development", "ConnectionStrings__Lab": connection}
    print(f"\nStudent copy: {root}")
    print(f"Open http://localhost:{APP_PORT}/   (the bug is present: a third click makes v3)")
    print("Press Ctrl+C to stop the app. Run 'python3 scripts/student-mode.py stop' to delete the copy and its database.\n")
    try:
        subprocess.run(["dotnet", "run", "--project", "src/EngineeringLab.Api", "--urls", f"http://localhost:{APP_PORT}"],
                       cwd=root, env=env, check=False)
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    if len(sys.argv) > 1 and sys.argv[1] == "stop":
        stop()
    else:
        start()
