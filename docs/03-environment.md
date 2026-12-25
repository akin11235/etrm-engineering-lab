# Lesson environment

How a learner gets a working, known starting point; how they save, reset and prove their work; and how that stays maintainable as lessons are added.

## Three mechanisms, three jobs

| Mechanism | Controls |
|---|---|
| Dev Container | The environment: SDK, database server, tools, extensions, variables |
| Git | The code state: starting points, reference solutions, releases |
| Database state | The business data: built from migrations plus seed data |
| Lesson manifest | Lesson-specific facts: which baseline it needs, its tests, its text |

A Dev Container is not a lesson. On its own it is a clean, empty workspace. Something must put a lesson's code and data into it.

## Baselines and saves

- A **baseline** is a reference starting state: code plus database. The start of lesson N is the reference system after lesson N-1, plus whatever the lesson must break or remove.
- Baselines belong to the author and change only when a new release is published.
- A **save** belongs to the learner: their code (a commit or branch) plus a dump of their database. A lesson can have several saves, so they can try two approaches.
- **Start fresh** copies any lesson's baseline into a new working copy. It never touches saves. This is how lessons stay independent.
- **Reset** is start fresh from the same lesson's baseline. Saves survive it, so reset never destroys work.
- A save records the **baseline version** it came from. Restoring it against a newer baseline gives a warning, not a silent failure.
- By default a lesson starts from the **reference** baseline. Starting from the learner's own earlier work is allowed but flagged, because a wrong earlier answer can make a later test fail for the wrong reason.
- "Passed" is stored against the baseline version it passed on.

## As built for the pilot (2026-12-25)

What exists today differs from the plan below. A learner gets a **lesson zip** (an exported starting repo with no history, the bug present). They run `docker compose up -d --wait` and `dotnet run --project src/EngineeringLab.Api`, open the page on port 5254, and use `lesson save` and `lesson restart` (the `tools/lesson` program) and `verify` (the checks, run over HTTP) from a second terminal. The database listens on host port 55432 so it does not collide with a PostgreSQL the learner already runs. There is no Dev Container yet. The author tests the student's experience with `python3 scripts/student-mode.py`, which runs the same zip on its own database (55442) and app port (5300) beside the repo. The first online release will be a download site (decision in `docs/04-decisions-and-risks.md`).

## Simplest version (the pilot)

No server, accounts or platform. A repo, Docker, and three commands.

- `lesson start 8`: create a branch from the lesson's starting point, recreate the learner's database, restore the lesson's data.
- `lesson save`: commit code, dump the database next to it.
- `lesson resume 8`: restore the learner's latest save.
- `dotnet test --filter Lesson08`: run the verification tests (the Prove step).

A Dev Container supplies .NET and Postgres, so the learner installs only Docker and an editor, and its start command calls `lesson start`.

This version keeps one frozen start state and one frozen solution per lesson (for example `lesson-008-start` and `lesson-008-solution` tags). That is fine for one or two lessons and does not scale: see the next section.

## Sustainable version

The cost of the simple version grows with every lesson: about 56 frozen states at 28 lessons, and git tags are immutable, so a fix to the core never reaches them. The sustainable version keeps **one source of truth** and generates the rest.

- **One reference system** with its tests. It is the finished, correct product.
- **A lesson is a package:** manifest, business text, seed data, verification tests, and a **patch** that removes or breaks the part the learner must build.
- **Start state = reference as it stands before the lesson + the lesson's patch.** The solution is the reference without the patch. Fix the core once and every lesson picks it up at the next build.
- **Baselines are built, never hand-edited.** CI builds each from migrations plus deterministic seed code and publishes it as a build artifact (not committed to git). A SQL dump is only a cache.
- **Red-green check on every lesson, in CI.** Build the start state and expect the verification tests to fail. Apply the reference solution and expect them to pass. A lesson that fails either check is not published. This catches most breakage when the core changes.
- **Release tags** (for example `v1.3`) name a whole set of lessons. Per-lesson tags are unnecessary. Fixes ship in a new release. Learners mid-lesson stay on their release; new starts get the latest.
- **Forward-only migrations**, replayed from empty for every lesson, so a schema change in lesson 6 cannot silently break lesson 20.
- **Everything pinned:** images, package versions, fixed clock, seeded data. A lesson built next year starts the same as today.
- **One place for versions:** the Dev Container pins SDK and database versions. The manifest refers to it and holds only lesson-specific facts.
- **Lessons are data,** validated by tests like any other data in this repo, so the catalogue, the docs and any later platform read the same files.

## Packaging and spoilers

- Give the learner an **exported starting repo with no history** (an archive of the start state), not a clone of the author repo. A clone carries the solution one checkout away.
- Run the **verification tests from outside the learner's workspace**, or from a copy checked against the original. Tests inside the learner's tree can be weakened to pass.
- Tests check **behaviour through the API and database**, not class names or code shape, so different valid solutions pass. The golden fixtures work this way.
- **Concurrency tests** (pilot 3, lesson 25) need a deterministic harness, or they are flaky.

## Seeing results

A learner must be able to see what the system holds, not only whether a test passed.

- **Test names state the business outcome.** "The restatement delta equals the difference in net settlement between the two runs", not "Test3".
- **A read-only state panel** shows the statements, versions and timeline for the lesson's data. It reads the API and database. It never says whether the lesson is passed, and at the start of a lesson it shows only what exists, not the expected result.
- **Pass or fail stays with the tests,** which run outside the learner's workspace.

The first version can be a generated static page. A small React app is only worth it if learners need to interact. See [05-learner-experience.md](05-learner-experience.md).

## Hosting, later

- Do not build a hosted editor. Use a Dev Container with a managed workspace service such as GitHub Codespaces, so the compute is not yours to run. It is a paid service past a free allowance.
- A per-learner database from a template on a shared Postgres, with a time limit and clean-up. Shared reference data (prices, market data) stays central, read-only and versioned, so a correction does not change a lesson mid-way. Only mutable data (trades, readings, settlement runs) is copied.
- **A Dev Container is not a security boundary.** Hosted learner code needs a separate container or VM per learner, limited privileges, resource limits, no access to other environments, and credentials for that learner's database only.
- Saves live as git branches in the learner's own workspace or fork. Do not build a save system.

## Staging

1. **Pilot:** the simple version, one lesson, on one machine, using a Dev Container.
2. **If the pilot works:** lesson manifests, generated baselines, the red-green CI check and release tags. No platform needed. This step is what makes it sustainable.
3. **Only if people want it:** managed workspaces, progress tracking, a catalogue site.

Each lesson costs a patch, tests, seed data and text to maintain for as long as the core changes. That is the reason to stop at the core 19.

## How learners access it

Access depends on the stage. The learner always works in the same kind of workspace (a Dev Container with .NET and Postgres) and always starts from a baseline the author built. Only the way they reach it changes.

**Pilot (two or three developers you know).** No account on the author's side. Each tester gets one of:

- **Local:** a link to the repo and these steps: install Docker and VS Code, open the folder, choose Reopen in Container, run `lesson start 8`. This is the only path that does not depend on a hosting provider.
- **Cloud:** a link that opens a Codespace. It needs a GitHub account, and who pays is unchecked. Easier for testers without Docker.

Lesson text is hand-fed (for example a markdown file in the repo). There is no website, login or progress tracking.

**If the pilot works (no platform yet).** Lessons are packaged and released by tag. Learners get an exported starting repo for a lesson, as a download or a generated repo, and run the same scripts. Saves are branches and dump files in their own copy. Access is still "get a repo, open it in a container". Selling or licensing access means deciding who gets the repo; no platform is needed.

**If people want more (a real product).**

1. The learner goes to a website, signs up and picks a lesson.
2. They press Start lesson. The platform creates a cloud workspace from that lesson's release and opens browser VS Code with the code, Postgres and tests running.
3. They work in the browser. The platform shows the lesson text, runs verification, records progress and stops idle workspaces.
4. Their work is saved to their own branch, with a database dump alongside.

This stage needs accounts, billing, a provisioning service, idle shutdown and per-learner isolation, which is why it comes last. Two things to check before building it: whether the platform can create workspaces programmatically from a lesson, and who pays for the compute. Both are unchecked.

## Illustrative layout

Not a commitment. The reference system lives in this repo (see ADR 0004); the lessons folder is not created yet.

```
.devcontainer/        devcontainer.json, docker-compose.yml
src/                  reference system (if kept here)
tests/                unit and integration tests
database/             migrations, seed code
lessons/
  003-corrected-prices/
    lesson.yml        manifest
    requirements.md   the learner's text, never the answer
    author/           design card and solution notes, never exported
    seed/
    tests/            verification tests, run from outside the workspace
    patch/            what the learner must build
```

## Requirements this design must meet

1. Every lesson starts from a known state, from a clean checkout.
2. Reset restores the exact starting state, every time, code and database together. Build and test reset before writing a second lesson.
3. Reset never destroys the learner's work.
4. Stop running processes before reset.
5. A baseline that fails its own tests is never published.
6. No dependence on the real clock or on unseeded randomness.
