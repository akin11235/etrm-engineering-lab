# Working in this repo

This is the product repo for ETRM Engineering Lab, and it also holds the C# reference system the lessons are built from (`src/`, `tests/`). No lessons and no Dev Container yet. See [README.md](README.md).

The lab is an independent product. `../etrm-simulator` is a separate Python and React project that teaches how the market works. Do not edit it from here, and do not read from it at build or run time (ADR 0005).

Status and next steps live in [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md) (decisions, open questions, risks). Keep status out of this file.

## Commands

```bash
dotnet build
dotnet test                                              # the Infrastructure tests need Docker running
dotnet test --filter "FullyQualifiedName~Real_day"     # one group of tests, by name
dotnet run --project src/EngineeringLab.Api            # then open http://localhost:5254/ (this repo is the finished solution: the bug is fixed, so no v3 appears)
docker compose up -d --wait                             # local PostgreSQL on host port 55432 (stop it with docker compose down)
dotnet tool restore                                    # pins dotnet-ef to the version in dotnet-tools.json
dotnet ef database update --project src/EngineeringLab.Infrastructure   # apply migrations to the local database
dotnet ef migrations add <Name> --project src/EngineeringLab.Infrastructure --output-dir Persistence/Migrations
python3 scripts/lesson_tools.py check lessons/008-late-meter-data     # the red-green check (needs Docker; a few minutes)
python3 scripts/lesson_tools.py export lessons/008-late-meter-data OUT_DIR   # build the learner's starting repo
python3 scripts/student-mode.py                         # run the lesson zip as a student (bug present), db 55442, app http://localhost:5300/
python3 scripts/student-mode.py stop                    # delete that copy and its database
```

CI (`.github/workflows/ci.yml`) restores, builds in Release and tests, and runs the red-green check for each lesson. It is green on GitHub (private repo `akin11235/etrm-engineering-lab`). The `gh` tool is not installed in the agent environment, so ask the owner to look at the Actions tab.

## Where things are

| What | Where |
|---|---|
| Domain rules, no framework or I/O | `src/EngineeringLab.Domain/` (settlement in `Settlement/`) |
| Use cases and ports | `src/EngineeringLab.Application/` |
| EF Core, adapters | `src/EngineeringLab.Infrastructure/` |
| REST endpoints | `src/EngineeringLab.Api/` |
| Fixture tests | `tests/EngineeringLab.Domain.Tests/` (`Golden.cs` reads and maps the fixtures; `SettlementGoldenTests.cs` runs every case) |
| Golden fixtures, owned here | `fixtures/golden/` (see its README) |
| Product, curriculum, environment design | `docs/01-product.md`, `02-curriculum.md`, `03-environment.md` |
| One folder per lesson. `author/` (card, mockup, build plan, `lesson.json`), `tests/` (verification tests) and `patch/` are never exported to learners. Lesson 8's step status is in `author/build-plan.md` | `lessons/<number>-<name>/` |
| The lesson page learners use (tabs Scenario, Task, Engineer, Data model, Verify, Troubleshoot, plus a slide-out "Simulator" drawer and a "Lessons" rail on the left), served by the API | `src/EngineeringLab.Api/wwwroot/index.html` |
| The look of that page (colour tokens, fonts, corner and border style), with the fonts in `wwwroot/fonts/`; other palettes are kept in [docs/07-colour-options.md](docs/07-colour-options.md) | `src/EngineeringLab.Api/wwwroot/theme.css` |
| The Troubleshoot tab's content: `common.html` (any lesson) and `lesson.html` (this lesson only), loaded when the tab opens | `src/EngineeringLab.Api/wwwroot/troubleshoot/` |
| Export and red-green tooling, shared by every lesson | `scripts/lesson_tools.py` |
| A guided tour of the code and tests, with exercises | `docs/06-tutorial-whats-in-the-lab.md` |
| What a learner does today, and the planned browser mode | `docs/05-learner-experience.md` (the old mock-up `lessons/008-late-meter-data/author/mockup.html` shows an earlier design) |
| Which infrastructure tier each lesson needs (provisional) | `docs/02-curriculum.md`, the decision in `docs/04-decisions-and-risks.md` |
| Architecture and decision records | `docs/reference-system/` (ADRs 0001 to 0005) |

## Rules

- **Mark market claims as unchecked** (IESO rules, republication behaviour, time-zone handling, data terms) until verified against the operator's own documents.
- **Nothing about the name is verified.** Trademark and domain availability for "ETRM Engineering Lab" have not been checked.
- **Lesson numbers come from the golden fixtures in this repo** (`fixtures/golden/`), or from a case run in this repo's own tests, never from invented figures. A figure worked by hand is labelled as such.
- **Golden fixtures belong to this repo.** They were first exported from the separate simulator and copied here. Change an expected value only with a stated reason in the decisions document.
- **Vocabulary:** "Part" is a curriculum group of lessons (1 to 5). "Help level" is how much help a learner chooses (Guided, Standard, Senior Dev); use "level" only for that. "Milestone" is a step in the product plan. The lesson page has six tabs (Scenario, Task, Engineer, Data model, Verify, Troubleshoot) a slide-out drawer called "The app" and a "Lessons" rail on the left. Do not mix in other words for these (for example "Stage" or "Phase"), so each term means one thing.
- **`src/` is the finished reference system, and a lesson's starting state is generated from it.** `lessons/<n>/patch/start-state.patch` takes the solution back out. Never hand-edit the patch: change the code, then regenerate it (the diff from the reference to the starting state, limited to the files the lesson changes). `main` is always all green; the red-green check proves the lesson's tests fail on the starting state and pass on the reference.
- **Nothing in the starting state may hint at the solution:** no comments, test names or messages that name it. The list of banned terms is `spoilerTerms` in `author/lesson.json`, and the export check fails on them.
- **Verification tests talk to the app over HTTP only** (`lessons/<n>/tests/`), so any correct solution passes.
- Keep the Domain project free of framework and I/O references. Money is `decimal`, rounded half away from zero to four places. Warnings are errors. The reference system is built in slices a lesson needs, starting with pilot 1.
- **Parsing stays out of the Domain project.** Fixture JSON is read and mapped in the test project.
- The mockup is a picture of the target, not working software. Do not claim a UI works unless it was seen in a browser.
- Record a choice someone might undo in the decisions document, with the reason.
- **Two environments, never mixed.** This repo is the admin copy (the finished solution; database 55432, app 5254). The student copy is `scripts/student-mode.py` (lesson zip, bug present; database 55442, app 5300). Never run one database under both code versions: the solution's unique index fails to build over the duplicates the starting state makes. Do not stop or restart the owner's app or containers, and do not run `docker compose down -v` on the owner's database, without being asked.
- **Name clash to watch:** the page's slide-out panel is called the **Simulator** (it simulates a meter data sender around the receiver, which is this lab's own system). It has nothing to do with the sibling project `../etrm-simulator`. Say "the Simulator panel" for the first and "the sibling etrm-simulator project" for the second.
- **The simulator is two systems:** a meter data sender (`sender.meter_files`, `/sender/...`, an external system the app plays) and the ETRM receiver (the settlement routes). Send and process stay one step. Keep the sender's table out of the settlement tables; the receiver only learns about a file when it is posted to it.
- **Vocabulary for lessons:** a lesson has a *Part* (topic), a *help level* (how much support) and an *infrastructure tier* (what it needs to run: 1 Code, 2 Data, 3 Application, 4 Systems). The three are separate. Tiers are provisional, for authors only and never shown to a learner; see `docs/02-curriculum.md`. Only tier 3 (lesson 8) is built.
- **Vocabulary for the data:** a *delivery period* is the usage being settled (account at a node for an interval, here one hour, `delivery_periods`); a *settlement statement* is one calculation of it (`settlement_statements`, `statement_version`). Do not say "settlement hour" or "run" in learner text. The Domain engine still says `deliveryHour` and `runVersion` on purpose (see the decisions doc).
- **Check the page in a browser on a throwaway app and database, never the owner's.** See "How to check the page in a browser" in [docs/04-decisions-and-risks.md](docs/04-decisions-and-risks.md). Stop only processes you started, and never touch other projects' containers on this machine.
- **Commit only when the owner says so**, one commit per request, staged with `git add -A`. The owner pushes (no GitHub credentials here). End the commit message with the co-author line the session gives you.
- **Propose before wiring UI or wording.** The owner reviews closely and answers one decision at a time in plain words. Show the shape, get a yes, then build, test, log it in `author/build-plan.md` and report.

## Working with the owner

- Check numbers by running them before writing them into a document or lesson.
- Propose and get a yes before building something the owner will see or use, such as a UI or a lesson.
- Write plainly. Keep the same word for the same thing across the docs.

## Git

- Ask before committing. One commit when asked for one, staging files by name.
- There are no GitHub credentials in the agent environment. The owner creates the remote and pushes from their own terminal.
