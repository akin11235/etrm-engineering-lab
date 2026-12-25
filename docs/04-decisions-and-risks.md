# Decisions, open questions and risks

Status of the whole project lives here. Add a line when you decide something someone might undo.

## Where things stand

(Updated 2026-12-25.) The lab is on GitHub (private, `akin11235/etrm-engineering-lab`). Projects and namespaces are `EngineeringLab.*`. The C# reference system has the hourly settlement engine (reproduces all 83 golden settlement cases, the restatement delta and the day-ahead clearing table) and the lesson 8 slice: settle an hour, accept a corrected meter file as a new run, and treat a repeat of the same file as no new run.

**Lesson 8, "Revised meter data after settlement", is built end to end and is the test bed for every later lesson.** The reference solution is in `src/`; the starting state is `lessons/008-late-meter-data/patch/start-state.patch`; eleven checks run over HTTP (`lessons/008-late-meter-data/tests/`, `mustFailAtStart` has five of them); the learner's page is `src/EngineeringLab.Api/wwwroot/index.html`. Three help levels exist (Guided, Standard, Senior Dev). `python3 scripts/lesson_tools.py check lessons/008-late-meter-data` is the red-green check, and `package` builds the learner zips into `dist/` (git-ignored). The step-by-step history of lesson 8 is the log in `lessons/008-late-meter-data/author/build-plan.md`.

**Last commits on this stretch (local until the owner pushes; CI on them is unconfirmed):** `6df189d` (the concurrent-repeat fix, checks 10 and 11, the page redesign, the retitle, already pushed and green), `d203edd` (run list title and key, "Original" chip), `891f1f6` (rename to delivery periods and settlement statements, with regenerated migrations and start-state patch), `2e54683` (database on host port 55432, keys first in the data model, `scripts/student-mode.py`). Run `git status` and `git log` to see where things are.

**Two environments on one machine.** The repo is the admin copy: the finished solution, database 55432, app 5254. `python3 scripts/student-mode.py` runs the lesson zip (bug present) in `/tmp/lab-student` with database 55442 and app 5300, and `student-mode.py stop` deletes it. They never share a database or port. Do not run one database under both versions of the code: the solution adds a unique index that duplicate statements from the starting state block.

**Next steps (owner, 2026-12-25):** push and watch CI (check 11), then do the cold run at each help level. After that, the download site for the pilot (see the decision on hosting below).

**Open items:**
- A cold run by the owner at each help level (Guided, Standard, Senior Dev), then a Reflect stage after it.
- The Settled hours dropdown holds one hour in this lesson, and the owner found it confusing at first sight (2026-12-25). Leave it as it is until the owner's cold run. It is still useful after a verify run, because each check leaves its own hour and the dropdown lets a learner open it to see the runs. If it still gets in the way, show a plain line when there is one hour and the dropdown only when there are several. Do not remove it.
- Push and confirm CI (`lesson-check` job). Check 11 (twenty copies at once) may be flaky: one earlier run failed once and the cause was not found. Watch it.
- Checked 2026-12-25 in headless Chrome: the Copy button copies the verify command when clipboard permission is granted; on a 390px phone screen nothing overflows except the Engineer tab, which is a little wider than the screen (432px, not yet fixed). Not checked on a real phone or with real touch.
- Trademark, domain and the operator's terms are unchecked (see below). They must be read through before the download site goes public.
- Before the download site: pick a host, decide repo visibility (private today), add a feedback form.
- Later lessons: lesson 9 is "Corrected meter readings" (a submitted reading is revised); keep its title distinct from lesson 8.

**How to check the page in a browser without touching the owner's data:** start a separate copy of the app on another port with a throwaway database on the lab Postgres container (`CREATE DATABASE chk_x`, run with `ConnectionStrings__Lab=...Database=chk_x...` and `--urls http://localhost:5258`), drive it with headless Chrome, then stop it and drop the database. Never point a check at the `engineeringlab` database on port 55432 while the owner is testing, and never use "Start again" there.

## Milestones

1. **Foundation.** The shared business model, PostgreSQL, the C# application, sample market and settlement data, the first reference workflows.
2. **Prove the format.** One pilot lesson by hand, then the three pilots, a standard lesson structure, automated verification, reproducible starting environments, and a check that lessons work independently. Give a pilot to two or three developers and watch where they get stuck.
3. **Make it sustainable.** Manifests, generated baselines, the red-green CI check, release tags.
4. **Platform and expansion.** Catalogue, provisioning, progress tracking, the remaining core lessons, then the extension lessons.

Do not start milestone 3 or 4 before milestone 2 has told you the format works.

## Decisions made

- **Shared business model and independent, bootable lessons,** with a progressive reference system behind them.
- **Business-first lessons** in the format Understand, Engineer, Prove.
- **C# / ASP.NET Core and PostgreSQL** as the core stack. A modular monolith first.
- **Three pilot lessons before any platform.**
- **Learner state is scoped to the learner.** Each learner has their own copy of mutable data, started from a central baseline. Saves are separate from baselines. Start fresh never touches saves.
- **Git is the source of truth for lesson content.** Environments are built from it, never hand-edited.
- **Build with a Dev Container, not a custom hosted editor.** A Dev Container supplies the environment and git supplies the code. They are not alternatives.
- **Core is lessons 1 to 19.** Market optimization (28) is out of scope for now.
- **Vocabulary:** Part (curriculum group, 1 to 5), Help level (Guided, Standard, Senior Dev), Milestone (product plan), Understand / Engineer / Prove (lesson steps). Each term means one thing.

- **The reference system lives in this repository** (2026-12-22), with no dependency on `energytrade` or the simulator at build or run time. `energytrade` is superseded. The lab is the priority, and the reference system is built in slices lessons need. See [ADR 0004](reference-system/adr/0004-reference-system-inside-the-lab.md).
- **Namespaces and project names are `EngineeringLab.*`** (2026-12-23), renamed from `EnergyTrade.*` to match the product while there was almost no code. Renaming later would touch every lesson patch, baseline and learner copy. If the product name changes after the name check, rename again before the first lesson ships.
- **A browser-only experience is the target; a local Dev Container is the pilot** (2026-12-23). Adoption is best when a learner clicks a link and starts, with nothing to install. A hosted workspace costs compute per learner, needs isolation and account handling, and has unchecked billing and terms, so it is built only after the pilot shows the lessons work. The same Dev Container file serves both, so every learner-facing choice is made hosted-ready: nothing depends on the learner's machine, verification runs outside the workspace, and each lesson's start state can be exported as a history-free repo. Order: local pilot, then a hosted trial for testers without Docker (which also measures cost per hour), then a website and launch flow only if both work. One cheap check comes early: whether a workspace can be created from a script and opened from a link.

- **The lab is an independent product** (2026-12-23). It does not depend on the separate simulator for data, numbers, scenarios, documents or tooling. The golden fixtures and eight scenario drafts were copied from it once and are owned here. The simulator is optional background reading and is left as it is. See [ADR 0005](reference-system/adr/0005-independent-of-the-simulator.md).
- **Learners see results through test names and a read-only state panel** (2026-12-23), not through a full frontend. The panel shows state, never a verdict, and at the start of a lesson only what already exists. See [05-learner-experience.md](05-learner-experience.md).

- **Lesson 8 is the first lesson built, on the idempotency version** (2026-12-23). The starting system has a naive revision endpoint, and the learner makes a repeated corrected file safe. It uses PostgreSQL from the start, with Testcontainers for tests. Lesson 8's design is in [lessons/008-late-meter-data/author/card.md](../lessons/008-late-meter-data/author/card.md), and its build plan and status are in [build-plan.md](../lessons/008-late-meter-data/author/build-plan.md).
- **The result viewer is a plain static page served by the API** (2026-12-23), reading the same JSON the learner can read with curl. It is not a React app. It shows state and never a verdict.
- **The same file id with different readings is refused with 409,** not ignored, because quietly ignoring it hides a data problem.
- **Lesson 8 is the test bed for every later lesson** (2026-12-23). Anything that is not specific to lesson 8 (the database layer, the test setup, the export and red-green tooling) goes in shared places, so lesson 9 can reuse it. Only lesson 8's own material goes in its folder.
- **The reference system is in `src/`; the starting state is generated from it** (2026-12-24). A lesson's `patch/start-state.patch` takes the solution out of the reference. So `main` is always green, and fixing the core once reaches every lesson. The red-green check (`scripts/lesson_tools.py check`) proves the lesson's verification tests fail on the starting state, pass on the reference, and that the learner export is clean and builds. This is the design in `docs/03-environment.md`, now built for lesson 8.
- **The learner export is an allowlist** (2026-12-24): `src`, `tests`, `fixtures`, the build files, and the lesson folder without `author/`, `tests/` or `patch/`. It leaves out `docs/`, `CLAUDE.md`, `.github/` and all history, because those describe the lessons and their solutions.
- **The lesson page has three tabs (Scenario, Engineer, Verify) and a slide-out drawer called "Live app"** (owner, 2026-12-24). The app is where the learner reproduces the bug and later checks the fix, so it is one place, not two tabs. It docks on the right on screens 1100px or wider (the page makes room), and is a sheet along the bottom below that. The learner can drag its edge to resize it, and the size is remembered. The data model lives on the Engineer tab. The duplicate-file rule is discovered in the app, then stated in Engineer and Verify. The product-level format (Understand, Engineer, Prove) is unchanged: Verify is only the page tab that carries the Prove step.
- **The data model is its own tab, between Engineer and Verify** (owner, 2026-12-25). It frees space on the Engineer page. The four tabs are Scenario, Engineer, Data model, Verify.
- **Ticket numbers follow the lesson number** (owner, 2026-12-25). Lesson 8's ticket is LAB-0801: lesson, then a two-digit ticket number. A later lesson with two tickets would use LAB-0802.
- **Troubleshoot is its own tab, set apart at the end of the tab row** (owner, 2026-12-25). It has no number because it is not a step. Its content is two files, `troubleshoot/common.html` for problems in any lesson and `troubleshoot/lesson.html` for this lesson only, so a new lesson replaces only the second. The connection pill opens it when it says "API unreachable". The task has no separate "stuck" button.
- **The task is its own tab, 02, with step tick boxes and a notes box** (owner, 2026-12-25). It no longer sits above every page. The ticket chip on the title line links to it, and the tab shows how many steps are ticked (for example 2/4). The ticks and the notes are saved in the learner's browser only; the page cannot write to the repository, so a notes file that travels with the code is not possible from here. The tabs are Scenario, Task, Engineer, Data model, Verify, then the unnumbered Troubleshoot.
- **Lesson text is a centred column, 800px at most** (owner, 2026-12-25). Short lines read faster and the page moves less when the app panel opens. The top bar, tabs and the Part strip stay full width.
- **A permanent but collapsible "Lessons" rail lists all 27 lessons by Part** (owner, 2026-12-24). Built lessons are dark with a "You are here" tag on the open one; unbuilt ones are grey and are not links. It is open by default on screens 1400px or wider and folded below that. Folded, it stays a full-height 44px strip with an arrow icon and the word Lessons, not a floating button. The learner's choice and which Parts are open are remembered. Lesson 28 is left out because it is out of scope. The list is `wwwroot/lessons.json`, and `lesson_tools.py check` fails if it drifts from `docs/02-curriculum.md` or marks a lesson built without a `lessons/` folder.
- **The look is "Paper and vermilion"** (owner, 2026-12-25). Warm paper, ink borders and sharp corners, one vermilion accent, Space Grotesk, IBM Plex Sans and IBM Plex Mono, all bundled in `wwwroot/fonts/` so the page is the same offline. The colours and type live in `wwwroot/theme.css`. Earlier palettes are kept in `docs/07-colour-options.md`, so one can be put back by pasting its token block.
- **The top bar holds the tabs, the connection status and "Open live app"; the task is a small ticket chip** (owner, 2026-12-25). The bar stays at the top while scrolling (not on phones, where it is too tall). The chip opens and hides the full task steps, which fold by themselves the first time the app is opened. A floating "Open the app" button stays at the bottom right as well.
- **A strip under the top bar lists the lessons of the current Part, and the rail lists all of them** (owner, 2026-12-25). The strip is hidden only while the rail is open on a screen 1100px or wider, since they would repeat each other. It has a short name for each lesson (`short` in `lessons.json`) and a button that opens the rail.
- **Three parts, kept separate in the design** (owner, 2026-12-24; a direction, not built). The **lab platform** is lessons, tickets, hints, progress and assessment. The **learner workspace** is the code, git history and attempts. The **runtime environment** is the API, database and test run. Today all three run on the learner's machine. Locked help levels and coming back to a lesson months later both need a hosted platform part, so keep the three from depending on each other more than they must.
- **Check 11 (twenty copies at once, five rounds) can prove a solution unsafe but cannot prove it safe** (2026-12-24). The ending says so. A burst on the first reference solution returned 500s, which fixed a real bug: the loser of a race can hit the run-version unique index first, so the store treats any unique violation as a possible repeat. Reordered readings are check 10.
- **The lesson does not say which file to change** (owner, 2026-12-24). Finding where a corrected file is handled is part of the skill, as it is in a real office, so the ticket names only the four projects and what each is for. Do not add "edit this file" to the ticket, the page or the hints. The line to hold: help with **friction** that teaches nothing (how to create a migration, which command to run, a port that is busy), never with **where to look** or **what the answer is**.
- **Skill levels change the help, not the lesson** (owner, 2026-12-24). A lesson has one reference system and one story. Levels differ only in how much help there is: the starting code, the ticket's detail, the hints, and the extra checks. Names: Guided, Standard and Senior Dev (owner, 2026-12-24). Not built yet: the owner will say when to proceed.
- **Curriculum groups are called "Part", not "Level"** (owner, 2026-12-24), so "level" can mean only the help level (Guided, Standard, Senior Dev). Do not use "tier" (it suggests paid plans), "stage" or "phase" (see the vocabulary rule).
- **One folder per lesson, with an `author/` subfolder.** Everything for a lesson lives in `lessons/<number>-<name>/`. The `author/` folder holds the design card and the solution notes. The export of a learner's starting repo leaves out `author/`, `tests/` and `patch/`, and the red-green check in CI fails if any of them appears in the export.

- **The page's side panel is called "Live app"** (owner, 2026-12-25). "Sandbox" suggested the place where you edit code, which this is not; the panel only shows the learner's running app. "The app" still means the learner's own program in running text. The panel has two stages: Setup (button 1, "Run the first settlement", which creates the starting hour) and The bug (button 2, "Simulate a corrected meter file"). A second click on button 1 shows the real 409 "already settled"; it is not disabled, it becomes "Settled".
- **Lesson 8 is titled "Revised meter data after settlement"** (owner, 2026-12-25), not "Late meter data": in the scenario the meter did report (100 MWh) and a revised file says 104, so "late" suggested missing readings. "Revised meter data" alone would overlap lesson 9, "Corrected meter readings", so the title says when the revision happens. The folder name `008-late-meter-data` is unchanged on purpose (scripts and zip names depend on it).
- **The run list shows a state chip per run: Original, Delta, Duplicate** (2026-12-25). Original is the first run. Delta is a later run from a corrected file not seen before, and its delta is the change in net settlement from the run before. Duplicate is a later run from a source file an earlier run already used, so it only appears while the bug is present. The short list gives the verdict; the line-by-line comparison below it gives the explanation, and its column headings carry the same chips. Its last column compares only the newest two runs ("v4 vs v3").
- **The floating "Open live app" button is gone; the top bar button is the only one** (owner, 2026-12-25), plus the link at the top of the Task tab. On a phone the top bar scrolls away with the page, so a learner scrolled down must scroll up to open the panel.
- **Notifications show only the latest message as a bar, with an "Earlier (N)" toggle** (owner, 2026-12-25). "What happened, in order" (the request log) is separate and keeps the last 10 requests.

- **Tables are `delivery_periods` and `settlement_statements`, with `period_start` and `period_end`** (owner, 2026-12-25). They were `settlement_hours` and `settlement_runs`. "Hour" was a vague name for what is being settled, and a period need not be an hour. A **delivery period** is the usage being settled: one account at one node for one interval, here one hour (twelve five-minute readings, kept in each statement's `inputs`). A **settlement statement** is one calculation of it: version 1, then one for each corrected file. "Statement" is the industry word, and "run" is the job that produces one. Names follow through: `delivery_period_id`, `statement_version`, routes `/settlement-statements`, JSON `periodStart`, `periodEnd`, `deliveryPeriodId`, `statements`, `statementVersion`, `statementCount`. A check constraint keeps `period_end > period_start`. The calculation engine in `src/EngineeringLab.Domain` is **not renamed**: it settles one hour, so it still takes `deliveryHour` and `runVersion` and its golden fixtures keep their keys. The API turns the period into that call and refuses a period that is not exactly one hour (422). Migrations were regenerated from scratch (the app was not released), so anyone with an older practice database must recreate it: `docker compose down -v && docker compose up -d --wait`.

- **The lab database listens on host port 55432, not 5432** (owner, 2026-12-25). A learner may already run PostgreSQL on 5432 for another project, and a first command must not collide with it. Inside the container Postgres still uses 5432; only the host side moved (`docker-compose.yml`, the connection strings, the troubleshoot text). `LAB_DB_PORT` overrides it. The app stays on 5254. The admin copy (the repo, the finished solution) and a student test copy (the lesson zip, the bug present) must never share a database or port: the student copy uses its own, for example database port 55442 and app port 5300. Switching one database between the solution and the starting state fails, because the solution adds a unique index that duplicate statements from the starting state block.

- **The first online release is a download site, not a hosted app** (owner, 2026-12-25). Testers get the lesson page and the zip and run the lab on their own machine with Docker and .NET; each tester has their own database, so there is nothing shared to secure or clash. A shared live app and a live copy per tester were considered and left until after the pilot: a shared app mixes testers' data and breaks checks 10 and 11, and a per-tester copy is the large piece of work in `docs/03-environment.md`. Still to do for the site: a host for the static page and zips (GitHub Pages or a small static host), a decision on whether the repo becomes public or the zips are hosted elsewhere (the repo is private today, so testers cannot download from it), a short feedback form, and the unchecked claims (trademark and domain, the operator's terms, market claims in the lesson) read through before strangers see it. The Reflect stage and the owner's cold run come first.

- **CI actions are on the Node 24 majors: `actions/checkout@v7` and `actions/setup-dotnet@v6`** (2026-12-25). v4 of both ran on Node 20, which GitHub is retiring, and CI printed a deprecation notice. Both new versions declare `node24` in their `action.yml`, and the only input in use (`global-json-file`) is unchanged. CI on the change was not yet seen when this was written: if a job fails on the actions, check this first. When GitHub retires another Node version, bump the majors again.

- **Hosted source for the locked help levels waits until after the pilot** (owner, 2026-12-25). Today a download holds only the levels packaged into it, and moving to a level with more help asks first and notes it in the browser: an honour system. Real locking needs a hosted service and accounts, which is the lab platform, and milestone 2 (a few developers doing the lesson) comes first. Package each learner the zip for their level and the problem mostly does not arise. Revisit if the cold runs show people peeking, or when the platform is built.

## Open questions

- **Final schema and domain boundaries.**
- **Local or hosted editing?** Learners editing locally in a Dev Container is the pilot default.
- **How automated assessment handles different valid solutions** beyond testing behaviour at the API and database level.
- **How learners get fixes mid-lesson,** and whether old saves are migrated.
- **Pricing, and whether the first customer is an individual developer or an enterprise training buyer.**
- **Name.** "ETRM Engineering Lab" is a working name. Trademark and domain availability are unchecked.

## Risks

| Risk | Why it matters | What to do |
|---|---|---|
| Per-lesson snapshots rot | Every schema change breaks old frozen states | Generate baselines from one reference system, with a CI red-green check |
| Verifying different valid solutions | Hardest unsolved problem | Test behaviour through the API and database, use the golden fixtures, run tests outside the learner's workspace |
| Concurrency tests are flaky | Pilot 3 depends on them | Build a deterministic harness before pilot 3 |
| Spoilers | A full clone contains the solution | Export the start state as a repo with no history |
| Tests can be weakened | Tests inside the learner's tree are editable | Run verification from outside, or from a checked copy |
| Scope | Parts 4 and 5 are separate disciplines | Core 19 first; optimization deferred |
| More than one stack for one person | C#, a small result viewer, later Next.js | Keep the viewer small and defer the platform until the pilot works |
| Unchecked market claims | Lessons could teach wrong rules | Verify against the operator's published rules before writing lesson text |
| Data terms | Redistributing operator data in a product | Check the operator's data licence before distributing any |
| Hosting cost and isolation | Dev Containers are not a security boundary | Defer hosting; isolate per learner when it comes |
| Audience unvalidated | The ETRM niche is small | Talk to a few ETRM developers before building beyond the pilot |
| Maintenance | Each lesson costs a patch, tests, seed data and text for as long as the core changes | Keep the core set small |

## Unchecked claims

None of these has been verified against the operator's own documents:

- How the operator republishes or corrects prices, and how corrections affect settlement.
- How 23 and 25 hour days are handled.
- When late or revised meter data is accepted, and how it is restated.
- The operator's data licence and what may be redistributed.
- Anything about competitors, pricing or demand.
