# Lesson 8: build plan and log

**For:** the lesson author. Not exported to learners.
**Design:** [card.md](card.md). **Picture of the target:** [mockup.html](mockup.html).

Each step pairs one backend piece with the learner-facing piece that matches it, so what the learner sees is always what the system really does. We review the pair before the next step starts.

## How a step is run

1. Say what the step builds and why, before building it.
2. Build it, with tests, and run them.
3. If the real thing differs from the mockup, update the mockup or the card, whichever is wrong.
4. Add a short entry to the log below: what was built, why, and anything that changed.
5. Show the owner. Commit only when they say so.

## The steps

| # | Backend piece | Learner-facing piece | We check before moving on | Status |
|---|---|---|---|---|
| 0 | Nothing | **The lesson card:** the story, the numbers (100 revised to 104, 4,000 to 4,200, +200), what is broken at the start, what the learner must achieve, the request and response format, and the test names | The owner approves the card | Approved 2026-12-23 |
| 1 | PostgreSQL through EF Core, a migration for stored runs, a Testcontainers test setup | "Look at the tables" section: how to open the database and what a run row holds | The migration builds a database from empty, and a test saves and reads a run | Built 2026-12-23, waiting for review |
| 2 | `POST` an hour's inputs: run the engine, store run 1 with a snapshot of its inputs | The state view shows run 1 (the "At the start" mockup state), and curl commands in the lesson text | The API returns the 4,000 statement from the fixture | Built 2026-12-24, waiting for review |
| 3 | The naive revision endpoint: creates run 2 from run 1's stored inputs, and creates another run each time it is called | The "After" state of the view, and lesson text that tells the learner to submit the same file twice and watch | One test shows run 2 at +200. One shows the duplicate bug: the file sent twice creates two runs | Built 2026-12-24, waiting for review |
| 4 | The read-only state view, a plain static page served by the API, growing from steps 2 and 3 | It becomes the page the learner uses, matching the mockup | The owner opens it and compares it with the mockup | Built 2026-12-24, waiting for review |
| 5 | The verification tests (`Lesson08...`) and the reference solution | The Prove step text, with test names that state business outcomes | Red-green: tests 7 to 9 in the card fail on the starting state and pass on the solution, and tests 1 to 6 pass on both. The export of the starting repo contains no `author/`, `tests/` or `patch/` | Built 2026-12-24, waiting for review |
| 6 | The starting-state branch and the setup commands | The finished lesson, ready to follow | The owner does the lesson cold, from a clean checkout, using only what is written | Not started |
| 7 | Nothing | Two or three developers try it while the owner watches | Note where each gets stuck | Not started |

Step 4 grows across steps 2 and 3: the page is extended each time, so the learner view and the API are never out of step.

## Decisions that shape the steps

All recorded in `docs/04-decisions-and-risks.md`.

- The idempotency version of the lesson.
- PostgreSQL from the start, with Testcontainers for tests.
- The state view is a static page served by the API.
- The same file id with different readings is refused with 409.
- One folder per lesson, with `author/` never exported.
- The duplicate-file rule is **discovered first, then stated** (owner, 2026-12-24): the Understand text mentions retries but not the rule or the word "idempotent"; the Prove step states it, with a hint ladder, in step 5.
- "Start again" is two different things: reset the data (a button, built in step 4) and reset the code (step 6, must save the learner's work first).

## Log

### Step 0: the lesson card (2026-12-23)

**Built:** `card.md`, the design of the lesson. No code.
**Why:** so the story, the contract and the tests are agreed before anything is built that depends on them.
**Changed from the outline:** the rule "a revision with a non-higher version is refused" was dropped from the learner's rules. The server assigns versions, so a revision can never carry a lower one. The engine's own guard stays and is already tested.
**Moved:** the card first went in `docs/lessons/`, then into this folder. The mockup moved here too. Both are author-only.
**Open:** how the duplicate hurts (count runs, or add an adjustments ledger), whether runs carry a clock time, and hints for a stuck learner. See the card.

### Step 1: the database foundation (2026-12-23)

**Built:**
- EF Core 10 and the Npgsql provider in Infrastructure: `LabDbContext`, two row classes, a design-time factory, and one checked-in migration (`CreateSettlementTables`).
- A pinned local `dotnet-ef` tool (`dotnet-tools.json`, version 10.0.16) so everyone runs the same version.
- A new test project, `EngineeringLab.Infrastructure.Tests`, with a shared `PostgresFixture` that starts a throwaway PostgreSQL 17 in Docker (Testcontainers) and applies the migrations. Four tests: the migration is applied and the tables are queryable; a run saves and reads back exactly (28-digit meter reading, four-decimal money); the same run version cannot be stored twice for an hour; an hour that has runs cannot be deleted.
- `look-at-the-tables.md`, a draft of the learner's first section. Its commands were run against the real database.

**Why:** every later step stores or reads runs, and the lesson is about what happens when the same file is stored twice, so the starting system needs a real database with real constraints, not an in-memory stand-in. SQLite or an in-memory provider would not enforce the same rules.

**Results:** 96 tests pass in Debug and Release (91 Domain, 1 Api, 4 Infrastructure). `\d settlement_runs` on a real database shows the columns and the one unique index on (hour, run version).

**Decisions:**
- The unique index on (hour, source file id) is deliberately absent. It is the solution to the lesson.
- Runs restrict deletion of their hour: history is never deleted by the database itself.
- Packages are on the 10.x line to match .NET 10. The latest packages (11.x) target .NET 11 and do not install. `Microsoft.EntityFrameworkCore` is pinned directly so the app and the tests resolve the same version.
- Migrations are marked `generated_code` in `.editorconfig`, because the strict analyzers (warnings are errors) reject generated code.
- The test fixture is shared infrastructure, not lesson 8 material, so later lessons reuse it.

**Not yet confirmed:** that CI passes with the new test project. GitHub's Ubuntu runners include Docker, so it should, but this is only known after the owner pushes.

**Changed from the card or mockup:** nothing.

### Step 2: settle an hour and store run 1 (2026-12-24)

**Built:**
- `POST /settlement-runs` and `GET /settlement-runs/{id}`. Layers: Api maps HTTP, Application has `SettlementRunService` and the `ISettlementRunStore` interface, Infrastructure has the EF store. A run's `inputs` column holds a snapshot of the trades, prices and meter readings, which step 3 needs to build run 2.
- Amounts are decimal strings (`"4000.0000"`). Money figures always have four places. Meter readings keep all their digits.
- Refusals: `422` for the wrong number of readings, an empty account or node, or an hour that does not start on the hour; `409` if the account, node and hour is already settled; `404` for an unknown id.
- In Development the app applies migrations at start (`Database:MigrateOnStart`), so `docker compose up` and `dotnet run` are enough.
- Shared test support: `PostgresFixture` moved to `tests/EngineeringLab.TestSupport`, so API tests and Infrastructure tests use one setup. The API tests start the real app in memory (`ApiFixture`) against a throwaway PostgreSQL. Each test uses its own account, so they share one database safely.
- 8 API tests, including the health check, which now also needs Docker.
- Learner pieces: `samples/settle-hour.json` and `settle-an-hour.md`, and a data-model diagram (Mermaid) in `look-at-the-tables.md`, added at the owner's request.

**Checked by hand:** the app was started and every call was made with curl: 201 with 4,000, 200, 404, 409, 422 for 11 readings and for a half-hour start.

**Results:** 103 tests pass in Debug and Release (91 Domain, 8 Api, 4 Infrastructure).

**Decisions:**
- Settling an hour that exists is `409`, not an update. This is not in the original card, which is now updated.
- Trades and prices use the domain records as the request shape. `SignedVolumeMwh` and `TotalLmp` are marked `[JsonIgnore]` so they are not stored in the snapshot.
- The clock is an injected `TimeProvider`, which answers the card's open question about a clock for recorded-at.
- `Microsoft.EntityFrameworkCore.Relational` is also pinned to 10.0.16: the app failed to start with a missing-assembly error until it was.

**Not yet confirmed:** CI with the new projects. The data-model diagram has not been viewed rendered.

**Changed from the card or mockup:** the card contract gained the `409` and the on-the-hour rule. The mockup is unchanged.

### Step 2b: the state page, in step with the backend (2026-12-24)

**Why:** the owner pointed out that after step 2 the learner could see nothing but curl output. The page was planned for step 4, which broke the lock-step rule, so it was pulled forward and will grow with each step.

**Built:**
- `wwwroot/index.html`, served at `/`: a settle button, a picker of settled hours, a runs table (one column per run, with a Change column once there are two runs), per-run details with the 12 readings, the data model, and a log of the calls the page makes.
- `GET /settlement-runs` (list of hours), `GET /data-model` (the tables, read from the EF model, so the diagram cannot drift from the schema) and `GET /samples/settle-hour.json`. The sample file in the lesson folder is embedded in the app, so the button and the lesson text use one copy.
- Amounts are never put through floating point in the page: differences between runs are computed on whole units of 1/10000.
- All data is shown with `textContent`, never `innerHTML`.
- 4 more API tests (list, data model, page served, sample file). 107 tests in all.

**Seen in a browser:** yes, headless Chromium, driven by a throwaway script (not in the repo): empty state, click, settled state, second click refused with the 409 message, no console errors; at 1280 and 400 pixels wide. Not seen: any other browser, keyboard use, or a screen reader.
**Found by looking:** at phone width the picker overflowed its card (fixed); two timestamps were printed raw (fixed).

**Decisions:** the button is the one write on an otherwise read-only page (owner's choice). Clicking it twice shows the 409, which is deliberate: it is the first lesson in "already done".

**Not done:** the mockup has not been updated to match (start/after toggle and Understand/Engineer/Prove tabs are still only in the mockup); the page will show run 2 and the duplicate in step 3.

### Step 3: the naive revision endpoint (2026-12-24)

**Built:**
- `POST /settlement-runs/{id}/revisions` with `sourceFileId` and `meterIntervals`. `SettlementRunService.ReviseHourAsync` takes the latest run's stored inputs, replaces the readings, settles as the next version, computes the delta with the engine's own `CalculateRestatementDelta`, and stores run N+1 with the file id. Refusals: `404` unknown hour, `422` wrong number of readings or no file id. Success is `201` with the new run.
- **It is naive on purpose:** it never looks at the source file id, so every call creates a new run. The reference solution changes `ReviseHourAsync` and the store.
- The page has a second button, "Send the corrected meter file", enabled once an hour is selected. Both sample files are embedded from `lessons/008-late-meter-data/samples/`.
- Learner text: `try-a-corrected-file.md`. It tells the learner to send the file twice and asks whether that is what they would want. It does not name the problem.
- 7 new API tests (114 in all). `KNOWN_BUG_the_same_file_sent_twice_creates_a_third_run` records the bug and is tagged `Lesson08=bug-in-the-starting-system`. Step 5 must delete it from the solution, and the learner's tests say the opposite.

**Seen in a browser:** headless Chromium, driven by script: settle, send the corrected file (run 2, 4,200, +200.0000), send it again (run 3, change 0.0000). The log shortens ids to `{id}`. No console errors.
**Found by looking:** the picker text was cut off and the log shortened paths badly (both fixed).

**Known gaps, on purpose or deferred:**
- Two revisions at the same moment can pick the same next version number. The unique index on (hour, version) stops the second, but the API would answer 500 rather than a clean error. Concurrency is lesson 18's subject, so this is left alone and noted.
- Revisions use run 1's trades and prices, as the card says. Corrected prices are lesson 3.

**Changed from the card or mockup:** nothing in the card. The mockup's "after" state is now real.

### Step 4: the page becomes the lesson (2026-12-24)

**Built:** a tab bar on the page with **Understand** and **Try it**. Understand holds the story, the engineering problem, the constraints, a "where to start" pointer and the terms, written from the approved card. Try it is the system view from steps 2b and 3. The chosen tab is kept in the address (`#try`), so a reload stays where you were. The page is titled "Late meter data" rather than "What the system holds".

**Compared with the mockup:**
- Matches: the three-part shape, the "What the system holds" table with a Change column, "What happened, in order", the terms list.
- Replaced: the "At the start / After" toggle. The page shows the true state, so it is not needed.
- Added beyond the mockup: the data model, the two buttons, the request viewer.
- **Not built yet, on purpose:** the Engineer and Prove tabs. The mockup's `lesson start 8`, `lesson save` and `lesson resume 8` commands, and its test output, were illustrative. They are built in steps 5 and 6, and the tabs are added then, so the page never describes something that does not exist.
- The mockup's constraint "a revised run whose version is not higher must be refused" was already dropped from the card. The page follows the card.

**Open decision for the owner:** the Understand text states the situation, including that senders sometimes retry, but does **not** state the rule that the same file sent twice must change nothing, and does not use the word "idempotent". The card says the learner should find the bug by trying. The explicit requirement belongs in the Prove step. If the owner wants the requirement stated up front, this is the place to add it. (The card's own constraints list does state it, so the card and the page now differ on purpose.)

**Seen in a browser:** headless Chromium: both tabs render, switching works, a reload on `#try` stays on Try it, no console errors. **Found by looking:** my new text styles leaked into the Try it tab and enlarged some grey text (fixed by scoping them to Understand). Not seen at phone width after adding the tabs.

**Not done:** a "start again" button. There is no way to reset the data except a `psql` command. Proposed to the owner.

### Step 4, addendum: Start again and Refresh feedback (2026-12-24)

**Built:**
- `POST /lesson/reset` and a **Start again** button (with a confirmation). It deletes all hours and runs in one transaction. It is allowed only when `Lesson:AllowReset` is true (set in `appsettings.Development.json` only); otherwise `403` and nothing is deleted. 3 new tests. **Results:** 117 tests pass in Debug and Release (91 Domain, 22 Api, 4 Infrastructure).
- **Refresh** now says what it found ("Refreshed at 09:18:33: 1 settled hour, 2 runs."). It previously re-read silently, so with no change it looked broken. The owner reported it.

**Seen in a browser:** on a separate copy of the app with its own database (port 5255, `engineeringlab_check`, since deleted): settle, revise, revise gives exactly v1 to v3; Start again empties the page, the picker and the table; settling again works; Refresh shows the message. No console errors. At 1280 pixels wide the Start again button wraps onto a second row of controls.

**Process note:** the owner was using the page in a browser on the shared development database while checks were being run. Clearing that database between checks wiped their practice data. From now on, browser checks run against a separate database and port.

**Still not built:** reset the code (step 6); the Engineer and Prove tabs (steps 5 and 6).

### Step 5: the reference solution, the verification tests and the red-green check (2026-12-24)

**The shape (from `docs/03-environment.md`, now built):** `src/` is the finished reference system, with the lesson's fix in it. `patch/start-state.patch` takes the fix out again, which gives the starting state learners get. So `main` is always green.

**Built:**
- **The reference solution.** A repeat of a corrected file returns the run it already produced (`200`). The same file id with different readings is refused (`409`). Readings are compared by interval start and value, not by order or text. A unique index on (hour, source file id) enforces it in the database, and if two copies arrive at once the loser is answered as a repeat. New migration `OneRunPerSourceFile`.
- **The nine verification tests**, `lessons/008-late-meter-data/tests/`, named as business outcomes and talking to the app over HTTP only. Shared helpers (`ApiFixture`, `SampleHour`) moved into `tests/EngineeringLab.TestSupport`.
- **`patch/start-state.patch`**: the eight solution files, generated as the difference from the reference to the starting state used in steps 1 to 4 (the page is not in it).
- **`scripts/lesson_tools.py`** with `export` and `check`, plus `author/lesson.json` (which tests must fail at the start, and the banned spoiler terms). The export is an allowlist, built from the working tree, with no history.
- **CI job `lesson-check`** runs the check for lesson 8.
- **Page:** tabs are now Scenario, Explore, Engineer, Prove. Engineer has the task, where to work and commands. Prove has the nine statements with how to check each by hand, and three hints. Notifications are a running list, and Start again uses a custom confirmation card and now clears both lists.

**Results:**
- Green: the reference passes all 9. Red: on the starting state exactly 7, 8 and 9 fail; 1 to 6 pass.
- The export has 63 files, no `author/`, `tests/`, `patch/`, `docs/`, `CLAUDE.md`, `.github/` or history, none of the banned terms, and it builds and passes its own tests (Domain, Api, Infrastructure).
- Whole repository: 125 tests pass in Debug and Release (91 Domain, 21 Api, 9 lesson, 4 Infrastructure).

**Found by the check, fixed:** the first run failed because removing the lessons folder from the export's solution file left a dangling tag. The first run of the tests also found that the answer to a repeat differed from the first answer by one digit of recorded time (the app has 7 decimal digits, the database keeps 6). The reference now rounds the clock to microseconds in the revision path.

**Spoilers removed from the starting state:** a test named after the bug, two code comments naming the fix, and a message on the page that hinted at a 200 reply.

**Seen in a browser:** the Engineer and Prove tabs, tab switching and the address, the notification list and the confirmation card, on a separate copy of the app. Not seen: phone width after these changes.

**Open (needs the owner):**
1. **How does a learner run the nine tests themselves?** The tests must not sit in their workspace, where they could be edited. Options: ship them compiled and run them over HTTP against the learner's running app (black box, which the tests already are), or a hosted runner later. The Prove tab says honestly that a one-command way is not built yet. Step 6 needs a decision.
2. **A ticket in the Engineer tab** (proposed, awaiting a yes): a fictional Jira-style ticket that carries the acceptance criteria and links each one to a Prove statement.
3. **Reset the code** (step 6).
4. The Explore tab's text and the Scenario "Where to start" pointer say "Explore". The older step 4 log entry still says "Understand" and "Try it".

### Step 5, addendum: the ticket in Engineer (2026-12-24)

**Built:** the Engineer tab now opens with a made-up, labelled ticket (LAB-408) instead of a plain task list: description, five acceptance criteria that point to the Prove statements, out of scope, and a comment from "Settlement Operations". The tick boxes are the learner's own notes, kept in the browser, and nothing reads them.

**Honest gap:** criterion 4 (two copies of a file arriving at the same moment) has no automated check. A reliable test needs a deterministic concurrency harness, which is lesson 18's subject, so the ticket says "no automated check: reason about it". The reference solution does handle it.

**Checked:** seen in a browser (ticket renders, ticks are remembered after a reload); the learner export still has none of the banned terms. Not re-run: the full red-green check (only page text changed since it passed).

### Page wording pass (2026-12-24)

**Changed (owner asked):**
- Tab 4 is now **Verify** (was Prove). "Prove" did not say what the learner does. The product format "Understand, Engineer, Prove" is unchanged; Verify is only the page tab. The ticket now says "Check 7" and so on.
- The Verify tab is split into **A. the new rule (checks 7 to 9)** and **B. what must keep working (checks 1 to 6)**. Each row is now "In Explore, do this" and "You should see", instead of "The system must" and "How to see it", which mixed the requirement with the test.
- Engineer has a **What you are working with** block: C# on .NET 10, ASP.NET Core, PostgreSQL 17 in Docker, EF Core, xUnit, and the prerequisites.
- "What happened, in order" is saved in the browser (last 10 steps), so a reload keeps it. Start again still clears it. A line under the heading says so.

**Seen in a browser (separate app and database, since removed):** Verify and Engineer tabs render; the address `#verify` opens the tab; the log survived a reload and was emptied by Start again; no console errors. **Not seen:** phone width.

**Found by the owner:** after testing the bug, adding the unique index failed with "could not create unique index" because the practice data held two runs from one file. Engineer now says to click Start again first, and gives a truncate command for when the app will not start. A cleaner fix (a migration that removes duplicates) is possible but teaches a different lesson, so it is not done. Tab rename: "still true" is now "Existing rules" and the new group is "New rule".

### Step 6a: the learner runs the nine checks (2026-12-24)

**Decision (owner):** ship the checks compiled. The learner gets a program, not the test source.

**Built:**
- `tools/verify`: a small console program (`verify`). It checks the app answers on `/health`, runs the compiled checks against it, and prints PASS or FAIL per check in plain words. Exit code 0 all pass, 1 some fail, 2 app not reachable.
- The lesson's test project builds two ways. Default (development and CI): with no `LAB_API_URL`, the tests start the app in memory, as before. Shipped (`-p:ShipBuild=true`): HTTP only, no reference to any app code, assembly named `Lesson08Checks`. The tests carry `[Trait("Check", "N")]` so the output can number them.
- The export now publishes the verifier into `lessons/<id>/verify/`. The export scan fails if that folder is missing, or holds any app, database or test-container library, or any `.pdb`.
- Verify tab: a "Or run all nine at once" section with the command `dotnet lessons/008-late-meter-data/verify/verify.dll`. The learner README mentions it too.

**Checked by running:** against a separate app and database, the shipped verifier gave 9 of 9 on the reference and failed exactly checks 7, 8 and 9 on the starting state (the other six pass); with no app running it says so and exits 2. The red-green check and all 125 tests pass.

**Known limits:** not tamper-proof (a learner could decompile it; this is teaching, not grading). The checks leave duplicate runs on the buggy version, so the output tells the learner to Start again before adding the unique index. The red-green check does not run the shipped verifier against a live app (it would need its own database); I did that by hand. **Not seen in a browser:** the new Verify tab section. Windows and Mac not tried.

### Step 6b: keep your work, start over, and troubleshooting (2026-12-24)

**Decision (owner):** the learner gets a zip.

**Built:**
- `python3 scripts/lesson_tools.py package <lesson> <out.zip>` makes the download: the exported starting repo plus one commit of history (branch `attempt-1`, tag `lesson-start`). It holds the start state only, so it has no solution one checkout away.
- `tools/lesson`, shipped as `tools/lesson.dll`: `save` commits the learner's work, `restart` saves it and then starts a new branch (`attempt-2`, and so on) from the starting point, `attempts` lists them. Nothing is ever deleted: the earlier attempt stays as a branch. It is a thin wrapper over git and needs git installed.
- The red-green check has a fourth stage: it unzips the download and uses the commands (save, change, restart, then checks the file is back to the start, the old attempt kept an unsaved change and a new file, and the listing is right).
- Engineer has "If something goes wrong": port 5254 busy (stop it, or use `--urls`), your own PostgreSQL on 5432 (stop it, move the lab database with `LAB_DB_PORT` plus `ConnectionStrings__Lab`, or use your own), database container not running, the unique index error, verify cannot reach the app, stale page, and start over. `docker-compose.yml` now reads `LAB_DB_PORT` (default 5432).

**Seen in a browser:** the Engineer tab with every item open, at desktop and phone width (no sideways scroll, no console errors). **Not tried:** the PostgreSQL port change end to end (I confirmed only that compose resolves the port), Windows, Mac.

**Still to do in step 6:** the cold run (owner does the lesson from the zip, using only what is written).

### First cold run, by the owner on Windows (2026-12-24)

**Found:** `docker compose up` failed with "failed to connect to the docker API ... dockerDesktopLinuxEngine": Docker Desktop was not running. The fix was on the Engineer tab, but a learner cannot open the page until the app runs, so it was unreachable when needed.

**Changed:** the learner README now lists what to install (.NET 10 SDK, Docker Desktop installed and running, git, a browser) and has a "If it does not start" table (Docker not running, port 5432 taken, port 5254 taken, the unique index error). The page keeps the longer version. Zip rebuilt.

**Lesson for later lessons:** anything a learner needs before the page exists must be in the README, not on the page.

**Second cold-run finding:** after a first `docker compose up` failed on a busy port, a second `up` started the left-over container with no port published, so the app got "connection refused". Fix for the learner: `docker compose down`, then `up` again. Added to the README table and to the Engineer tab. Zip rebuilt.

**Third cold-run finding:** on a new database the first start prints a red `fail:` line about `__EFMigrationsHistory` (EF Core looks for its history table before creating it). Harmless, but it reads as an error. Documented in the README. Not suppressed, because the same log category carries the real "could not create unique index" error learners must see. **Result so far:** after the container was recreated, the app started from the zip, migration applied, listening on 5254. Browser walk-through by the owner: pending.

**Fourth cold-run finding:** the owner ran `verify` from the folder that holds the unzipped folder, one level above the repository, and got dotnet's "specified command or file was not found". Every lesson command assumes the repository folder, and the zip nests it. README and the page now say how to tell you are in the right folder (`docker-compose.yml` is there) and to use a second terminal for commands while the app runs. Zip rebuilt.

### Fifth cold-run finding: "I don't know what to do" (2026-12-24)

**Found (owner, as a first-time user):** with the app running, the page never said what the learner is asked to do or in what order. "Where to start" sat low in Scenario and ended in a question.

**Built:** a **Your task** block above the tabs, on every tab. One paragraph (you are the engineer on LAB-408; make a retry safe, then check your work), four plain-text steps (See it, Understand it, Fix it, Check it), a **Start: open Explore** button and a **Stuck or something will not start?** button that opens Engineer at the troubleshooting section. The steps do not tick themselves (owner's choice). Scenario's "Where to start" is now "Next". No time estimates yet: they would be guesses until the cold run is timed.

**Seen in a browser:** the block renders at desktop and phone width; both buttons work; the block stays on every tab; no console errors.

### Ending and Hint 4 (2026-12-24)

**Built:**
- **Hint 4** on the Verify tab: how to create a migration in this project (`dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/EngineeringLab.Infrastructure`). Checked by running it on a copy of the starting state. It must NOT use `--startup-project src/EngineeringLab.Api`: that fails because the Api project does not carry the EF design package. A copy that has never been built also fails ("Assets file not found"), but a learner who has run the app has restored it.
- **The ending**: `author/ending.txt`, embedded in the shipped checks, printed by `verify` right after "All 9 checks pass." Not shown on failure, so it is no spoiler. (It is compiled in, not encrypted, so a determined learner could still read it.) On failure the old reminder about Start again is shown instead; on success it is not.

**Checked by running:** the shipped verifier against the solved app prints all 9 PASS and then the ending; Hint 4 seen in a browser, no console errors.

**Decision recorded:** skill levels change the help, not the lesson (owner). Not built: the owner will say when to proceed. The levels are named Guided, Standard and Senior Dev ("Open" was not liked).

**Mistake to avoid:** a check app pointed at port 5432 can land on the learner's database (it created a database in the owner's zip container once). Use a different port for check databases.

### Skill levels, step 1: the mechanism (2026-12-24)

**Plan (owner approved):** levels change the help, not the lesson. Guided adds a marked outline in the code, names the file and gives a three-step approach, with six gentle hints. Standard is as built. Senior Dev has a two-sentence ticket, no hand-check table, and one hint. Same nine checks and same ending for all. Senior Dev gets no extra hard checks yet (they need the concurrency harness).

**Built (no visible change for Standard):**
- The page has three slots, filled from `/level/ticket.html`, `/level/verify.html`, `/level/hints.html`, plus `/level/level.json` (id and name, shown as a badge, "Level: Standard"). The Standard files are the old page text moved out unchanged.
- `package` and `export` take `--level <name>` (default `standard`). A level lives in `lessons/<id>/levels/<name>/`: those four files, and optionally a `start-state.patch` applied on top of the starting state (for Guided's outline). Only the chosen level's files go into the zip, and `levels/` is never exported, so a learner cannot read the other levels' text. The zip README says the level.
- Tests: the four level files are served, and the default level is Standard.

**Checked:** the Engineer and Verify tab text is character-for-character identical to the previous commit (6018 and 3114 characters), the ticket tick boxes still persist after a reload, the badge shows, no console errors. A throwaway level proved the switch (its text replaced the standard files in the export, the README named it, other levels did not ship, an unknown level is refused); the throwaway was removed. **Not yet:** the red-green check does not loop over levels (step 4), and there is no real second level yet (steps 2 and 3).

### Skill levels, step 1 reworked: sub-tabs under Engineer (2026-12-24)

**Decision (owner):** the level is chosen on the page, not at download. Engineer holds three sub-tabs, **Guided | Standard | Senior Dev**, each with that level's **ticket and hints**. Verify is the same for every level (it only points to the hints now). The "Help level" pill is gone. All levels change help, not the lesson.

**Built:**
- Content per level at `/level/<id>/ticket.html` and `/level/<id>/hints.html`, listed most help first in `/level/levels.json`. A level is fetched only when shown. A level whose files are not in the download shows "<name> is not part of this download." (this is the locked state, ready for a hosted service later).
- Switching to a level with **more help** asks first ("Show Guided help? This is noted on this page") and records "Help used: Guided, <date>" in the browser; it asks once per level. Switching to less help asks nothing. The choice and the note survive a reload. Local only: an honour system, not protection.
- `package` and `export` take `--levels standard,guided,...` (default `standard`). Only the listed levels' folders from `lessons/<id>/levels/<id>/` ship; unlisted levels are not in the zip at all. `levels/` is never exported as a folder.

**Checked in a browser (separate copies):** compared with the previous commit, no line of the Engineer or Verify text was lost (only the sub-tab strip and the Stuck? pointer are new); ticks persist across sub-tab switches; Guided and Senior Dev show "not part of this download" on a Standard-only copy; on a copy with a temporary Guided level, the card appears, Cancel keeps Standard, Confirm shows the text and records the note, a reload keeps both, Standard needs no card, Guided a second time needs none; phone width has no sideways scroll; no console errors. The temporary level was deleted. **Not yet:** Guided and Senior Dev text (step 3), and the red-green check does not yet loop over level combinations (step 4).

### Rename: curriculum "Level" is now "Part" (2026-12-24)

So that "level" can only mean the help level. Parts 1 to 5 in `docs/02-curriculum.md`, the vocabulary lines in `CLAUDE.md` and `docs/04-decisions-and-risks.md` (with a recorded decision), the README link text, the page's eyebrow ("Lesson 8 · Part 2, market operations and settlement") and the old mockup. The word "tier" is avoided because it suggests paid plans.

### Help levels, mechanism v3: help lives in the hints (2026-12-24)

**Decision (owner):** the help for each level is baked into its hints. One shared ticket for everyone (`/level/ticket.html`); every level has its own `hints.html`; a level MAY also have its own `ticket.html` (declared with `"ownTicket": true` in `levels.json`). Planned use: Guided and Standard share the full ticket and differ in hints (Guided's hints name the files, give the three steps and the migration commands); Senior Dev has its own two-sentence ticket and one hint.

**Built:** the shared ticket moved to `level/ticket.html`; the page uses a level's own ticket if `ownTicket`, else the shared one; a level exists only if its hints load. Packaging is unchanged (`--levels`; a level folder holds `hints.html` and optionally `ticket.html`).

**Checked in a browser, with temporary placeholder levels (deleted):** Standard's Engineer and Verify text has no line added or removed compared with the previous commit. Senior Dev shows its own ticket and hint and no acceptance criteria. Going from Senior Dev up to Standard or Guided asks first and records "Help used: ..."; the shared ticket returns with the tick boxes kept; a reload keeps the level and the note; phone width has no sideways scroll; no console errors. Note for writers of tests: hint text sits inside closed accordions, so read `textContent`, not `innerText`.

**Not yet:** the real Guided and Senior Dev files (step 2), and the red-green check does not yet export and scan every level (step 3).

### Guided is written (2026-12-24)

`levels/guided/hints.html`: six hints that go from the symptom to the answer. Hint 1 start from the symptom (the repeated Source file line), 2 where to look (three file paths and the method), 3 recognise a repeat, 4 decide what to answer (200 for a repeat, 409 for different readings, change what the method returns, add a new error, look at how the endpoint maps errors), 5 make the database enforce it (the unique rule and the migration commands), 6 when the database says no (catch it, answer as a repeat; the duplicate-data error). Guided uses the shared ticket. No banned solution terms, no em dashes.

**Seen in a browser** against the running server: clicking Guided asks "Show Guided help?", confirming shows the shared ticket and the six hints, and the page notes "Help used: Guided". A zip built with `--levels standard,guided` contains the Guided hints, and its README lists both levels. The default zip still holds Standard only. **Not yet:** a cold run by someone using Guided; Senior Dev's files.

### Senior Dev is written; the check covers every level (2026-12-24)

`levels/senior-dev/ticket.html`: the LAB-408 frame with a two-sentence description ("Finance has received two corrected statements for one meter file. Senders retry, and we cannot stop them, so make retries safe."), no acceptance criteria, no tick boxes. `levels/senior-dev/hints.html`: one hint (run the check command, see "If something goes wrong", or choose more help; noted, nothing wrong with it).

The "Your task" step 2 now reads "Open Engineer, read the ticket, and choose how much help you want", because the ticket no longer says what "fixed" means at every level and the level choice was easy to miss.

**Seen in a browser** against the running server: Senior Dev shows its own ticket and one hint; moving up to Standard asks first and notes it; no console errors.

**The red-green check now** exports and scans every level that exists, builds that export, puts all levels in the zip it tests, and also checks that a download made without `--levels` holds Standard only.

**Not yet:** a real person doing the lesson at each level; a hosted source for locked levels; extra hard checks for Senior Dev.

### Found by the owner: a 500 instead of run 3 (2026-12-24)

**What happened:** after sending the corrected file twice on the starting build, the second send gave a 500. The database held the migration `OneRunPerSourceFile` (the unique rule, applied earlier when the fixed app ran against it) while the running app was the starting build without it, so the duplicate insert hit "duplicate key value violates unique constraint". I dropped the index and its migration record from the dev database by hand (rows kept) to match the running code.

**Why it matters for learners:** `lesson restart` restores the starting code but not the database. After a restart, the old schema change remains, and Start again only clears rows. Fixed: `restart` now says so and gives `docker compose down -v` then `docker compose up -d --wait`; the README table and the Engineer troubleshooting list have a row for "500 when I send the same file twice after starting over".

**Also noticed, not changed:** the run details show a field called "Idempotency key". It comes from the settlement engine's own output. The Scenario avoids the word idempotent on purpose, so a learner can read the hint in that label. Needs an owner decision.

### Log: The app drawer replaces the Explore tab
- Explore is now a right-edge drawer called "The app". Docks at 1400px and wider (page shrinks to make room), overlays below, full-screen sheet on a phone. Escape and Close shut it; focus moves in and returns; open state is remembered; `#explore` in the address opens it.
- The data model moved to the Engineer tab. "What happened, in order" stays in the drawer.
- Label "Idempotency key" renamed "Run key" (a spoiler for the rule). The column is still `idempotency_key` in the data model panel.
- Checked in a headless browser at 1600, 1100 and 390 wide: open, close, Escape, reload, hash, settle, no console errors.
- Page test now looks for the drawer and the data model heading.
- Still to do: "Reproduce the problem" box, "same source file" note under the runs table, Verify command first with "open the app" buttons.

### Log: the app panel docks from 1100px and can be resized
- Docks on the right from 1100px wide (default 520px). Below 1100px it is a bottom sheet, half the screen high, and the page keeps room above it so text stays readable.
- Drag the edge to resize (arrow keys work too). Sizes are remembered separately for the side panel and the sheet.
- Checked in a headless browser at 1600, 1200, 1000 and 390 wide: open, drag, reload keeps the size, keyboard resize, no page-wide sideways scroll, no console errors. Not tried on a real touch device.

### Log: tabs first, compact task, tinted app panel
- The tabs now sit directly under the title and stay at the top while you scroll. "Your task" is below them and folds to one line ("Your task: LAB-408 ...", with Show steps / Hide). It folds by itself the first time the app is opened, and the choice is remembered.
- The app panel has a pale teal background so it reads as a different thing from the lesson text. Cards inside stay white.
- Checked in a headless browser at 1400 wide: first visit, after opening the app, tabs stay at the top when scrolled, fold state kept after reload, no console errors.

### Log: "Reproduce the problem" box
- Top of the app panel, three plain steps and a closing line about repeating them after the fix. No file names. It starts open and can be folded.
- Numbers checked on a throwaway app and database against the starting build: v1 owes 4,000, v2 owes 4,200 with +200, and the third click of the corrected file adds a third run (the bug).

### Log: "same source file" note
- Under the runs table, a yellow note appears only while one source file has produced more than one run: "v2 and v3 came from the same source file (...)". It names no fix.
- Checked on two throwaway apps: the starting build shows it after the third click; the fixed build never does (the repeat returns the original run, so there is no v3).

### Log: Verify puts the command first
- Verify now opens with the command ("Run the check"), then a folded "Check by hand in the app" section holding the two tables (new rule, existing rules). Each of the nine rows has an "Open the app" button.
- Seen in a headless browser at 1400 wide: command block first, tables fold open, the button opens the app panel, no console errors. Not yet seen by a learner.

### Log: the Lessons rail
- A left rail, permanent but collapsible, lists all 27 lessons under their five Parts. Lesson 8 is dark with a "You are here" tag; the rest are grey and not clickable. Part 2 is open by default; open Parts and the rail's state are remembered. Hide and show is an arrow icon. Folded, the rail stays a full-height 44px strip (arrow plus the word Lessons) and the page keeps 44px for it. Open by default from 1400px wide, folded below. The "one is built so far" line was removed. Under 1100px it overlays the page; at 1100px and up it makes room.
- The list is `wwwroot/lessons.json`. `lesson_tools.py check` now compares it with `docs/02-curriculum.md` and with the `lessons/` folders.
- Headless browser at 1600, 1200 and 390 wide: opens, hides, remembers, makes room beside the docked app panel, no sideways scroll, no console errors. Not seen on a real phone.

### Log: two new checks, and a bug found in the reference solution
- **Found by a burst test:** with 20 copies of one file sent at once, the reference solution returned 500s. The loser of the race hit the run-version unique index first, and the store only turned the source-file index into a "repeat". Fixed: any unique violation on the insert is treated as a possible repeat; the service reloads the hour and answers with the run that file produced, or, if a different file took that version, answers 409 "send the file again". `start-state.patch` was regenerated for the two files this touches.
- **Check 10:** the same file id with its 12 readings in reverse order is a repeat (200, the original run). The solution already did this and the ticket says "in any order", but nothing tested it.
- **Check 11:** 20 copies at once, five rounds: every answer is 200 or 201, exactly one is 201, exactly two runs. A failure proves the code is unsafe; a pass is strong evidence, not proof.
- **Red-green:** the reference passes all 11. The starting state fails 5 (7, 8, 9, 10, 11). A half fix (check in code, no database rule) passes 7 to 10 and fails 11 with 500s; in one run it passed round 1 by luck, so the check runs five rounds.
- **Not yet done (waiting for the owner's wording):** the page, ticket, hints, ending, Verify table and README still say nine checks and describe the old set; `mustFailAtStart` is already updated.
- Header now reads "ETRM Engineering Lab: An enterprise engineering training environment". The rail's width-based default is no longer saved as if the learner had chosen it.

### Log: checks 10 and 11 wired in; new look
- Checks are now eleven. Verify page, task strip, ticket (boxes 3 and 4 point at checks 9, 10 and 11), Senior Dev hint, card and ending updated. The ending no longer says the learner added a unique index; it says what check 11 shows and that a pass is evidence, not proof.
- Checked end to end: the shipped `verify.dll` from the rebuilt zip, run against the fixed build on a throwaway database, prints 11 passes and the ending.
- One red-green run failed once and passed on every later run (6 test runs and 3 full checks). The failing output was not kept. Watch check 11 for flakiness.
- Look: the owner's palette (crimson active tab, deep green banner and floating button, white rail with a border, recessed grey table headers, dark terminal box with a Copy button, a pill for the connection status).

### Log: Paper and vermilion look, header and strip
- New look from the owner's palette and type spec (`wwwroot/theme.css`, fonts in `wwwroot/fonts/`, options kept in `docs/07-colour-options.md`).
- Top bar: brand and tagline, the three tabs as one segmented control, a connection status with a dot, and "Open the app" (it says "Close the app" while the panel is open). The task is now a ticket chip with Steps/Hide; the full steps sit below it. The floating "Open the app" button stays.
- Verify: a terminal block with a TERMINAL label and Copy, a "CLI · 11 CHECKS" tag (counted from the table rows), and two-digit check numbers in the accent colour.
- A strip under the bar lists the current Part's lessons with short names; "Other parts" opens the rail. Hidden while the rail is open on wide screens.
- Seen in a headless browser at 1500, 1000 and 390 wide. Not seen on a real phone. The Copy button's clipboard path was not exercised (headless blocks it).

### Log: Data model tab
- The data model moved off the Engineer page to its own tab, between Engineer and Verify. Tabs: 01 Scenario, 02 Engineer, 03 Data model, 04 Verify. Standard Hint 1 now points at the Data model tab. `#model` in the address opens it.

### Log: header, ticket number, reading width
- The ticket is now LAB-0801 (lesson number, then a two-digit ticket number). Earlier log entries still say LAB-408; that was the name at the time.
- Header: brand and mono tagline on the left, "API & DB connected" and "Open app / Close app" on the right, then the four tabs across the full width as one row. Only the tab row stays at the top while scrolling (and not on phones, where the tabs are two rows of two).
- Reading width: the title block, the task and the lesson text are a centred column, 800px at most. The ticket chip sits on the title's line and the lead text runs the full column below it. With the rail and the app both open the column is about 620px; with the rail folded and the app open it stays 800px.

### Log: Troubleshoot tab
- A fifth tab, "? Troubleshoot", set apart at the end of the row. Content moved off the Engineer page into `wwwroot/troubleshoot/common.html` (ports, Docker, database, stale page, start over) and `lesson.html` (the 500 after starting over, "could not create unique index", verify cannot reach the app). Loaded the first time the tab opens.
- The "API unreachable" pill opens it. The task no longer has a "Stuck or something will not start?" button. The Guided and Senior Dev hints and the download README point at the tab.
- Seen in a headless browser at 1500 wide. Not yet seen on a phone.

### Log: Task tab, step ticks and notes
- "Your task" moved off the top of every page into tab 02. Tabs: 01 Scenario, 02 Task, 03 Engineer, 04 Data model, 05 Verify, ? Troubleshoot. The ticket chip's "Open task" and a "Next: your task" button at the end of Scenario go there.
- Four tick boxes, one per step, and a "My notes" box. Both are saved in the browser (`lab8-steps`, `lab8-notes`); the tab shows the count of ticked steps. The auto-fold of the task is gone.
- Seen in a headless browser: tick two steps, type a note, reload, both are still there; the chip and the Next button open the tab; no console errors.

### Log: refined task header
- The task page opens with a header row: "YOUR TASK" on the left, and the app link on the right with a line under it. The link reads "Open app →", then "App open on right →" while the panel is docked, or "App open below ↓" when it is the bottom sheet. The bottom "Start: open the app" button is gone.

### Log: the side panel is the "Live app"
- The panel that shows the running app is now called "Live app" (first tried "Live app", dropped because it suggests the place where you edit code) (drawer title, floating button, top bar button, task link, Verify tables and buttons, tool messages, Guided hint 1). "The app" now only means the learner's own running program, so the two no longer share a name. The element ids (`app-drawer` and so on) are unchanged.

### Log: data model tab after Verify, one-to-many diagram, row counts in the live app
- Tabs are 01 Scenario, 02 Task, 03 Engineer, 04 Verify, then Data model (database icon, unnumbered) and Troubleshoot.
- The data model shows the tables side by side with a connector: 1 at the table the key points to, many at the table that holds the key (one to one if the key column is unique). Stacks vertically on narrow screens.
- The live app panel shows "In the database: settlement_hours N rows, settlement_runs N rows" under the buttons, updated after every action, so a learner sees the extra run without leaving the live app.

### Log: live app panel refinements
- Numbered full-width buttons (1. Settle the sample hour, 2. Send the corrected meter file); "Reproduce the problem" is a fold, open by default (the learner can collapse it); Settled hours has a label with Refresh and Start again on one line.
- Notifications show only the latest message as a coloured bar (green for success, red when a repeat made a new run). "What happened, in order" keeps the history.
- A short run list on top (Run, Metered, Net owed, Change, State) with chips Immutable, Delta and Duplicate. The Duplicate chip shows when a run has the same source file as an earlier run, so it only appears while the bug is present. The line-by-line comparison moved into a closed fold "Compare the runs line by line".
- Checked in a browser against the reference (chips Immutable, Delta) and the start state (Immutable, Delta, Duplicate), on throwaway apps and databases.

### Log: live app layout, actions beside results
- The panel's action card is two panes: left, 1. Settle the sample hour, the Settled hours dropdown, 2. Send the corrected meter file (the order the learner works in); right, the row counts and the short run list with state chips. From about 600px of card width they sit side by side (a container query, so it follows the panel width); narrower, the results sit under the buttons.
- Once the sample hour exists, button 1 becomes a quiet "1. Settled ✓" and stays clickable, so a second click shows the real 409 "already settled" message. Start again restores it.
- "Settled runs" lower in the panel is the original line-by-line table, open by default, then the duplicate note and a card per run.
- Checked in a browser at the docked width and at 900px, on a throwaway app and database. At 900px the page tabs were clipped, so tab text shrinks when the page column is under 520px.
- "The requests the buttons send" fold sits full width below the buttons and run list, above the notification. When the panel is wide the two requests sit side by side.
- Notifications: the latest is the coloured bar. An "Earlier (N)" button on the label line opens the older messages (up to 20 are kept) as a plain list under it, and "Hide earlier (N)" closes it. Clear removes all and hides the button.

### Log: run list and comparison table share the verdict
- The short run list keeps only Run, Net owed and State; the figures it repeated live in the comparison table.
- The line-by-line table's column headings carry the same chip (Immutable, Delta, Duplicate), the last column says which pair it compares ("v4 vs v3"), and a note appears when every line says "same" (the newest run repeated the one before). The table scrolls sideways inside its card when there are many runs.
- Checked in a browser against the start state with 4 and 5 runs.
- The "In the database" row counts sit in a full-width strip below the buttons and run list, above "The requests the buttons send".

### Log: lesson 8 retitled
- The title is now "Revised meter data after settlement" (rail short name "Revised after settlement"). "Late meter data" suggested readings were missing; in this lesson the meter reported 100 MWh and a revised file says 104. "Revised meter data" alone would overlap lesson 9, "Corrected meter readings", so the title says when the revision happens. The folder name `008-late-meter-data` is unchanged so scripts and zip names keep working.
- Changed: page heading, rail list, curriculum doc, lesson.json, card, ticket component line, and the wording of the unchecked market claim ("how a real operator treats revised meter data").
- The buttons, hours dropdown and run list sit in an inner box labelled "Do it and see the result", inside the actions card; the row counts, the requests fold and the notification stay outside it, below. The rail's current-lesson row lets a long title wrap beside its number, with the "You are here" badge under it.
- Button 2 is now "2. Simulate a corrected meter file" everywhere it is named (Task steps, Reproduce box, Verify tables, the requests note, the try-a-corrected-file guide). Both buttons have a help line: what the click simulates, and that clicking button 2 again simulates the file arriving twice.
- Button 1 is now "1. Run the first settlement" (was "Settle the sample hour"), tagged SETUP, with a help line saying it sets the scene and is done once, first. Button 2 is tagged THE BUG. The old name is replaced everywhere it was used as a button name (Task steps, Reproduce box, Verify tables, requests note, settle-an-hour guide, empty-state text).

### Log: run list title and key, "Original" state
- The short run list has a title ("Runs for this hour") and a one-line key under it (Original, Delta, Duplicate). The first run's chip is "Original" (it was "Immutable", but every run is immutable).
- Handoff: the status, open items and the browser-check method are in docs/04-decisions-and-risks.md, "Where things stand".
- A help line under the Settled hours dropdown says what it is for (it picks the hour the run list, comparison table and button 2 follow; after verify, each check leaves its own hour).
- The floating "Open live app" button at the bottom right is removed; the top bar button and the Task tab link open the panel. Task text says "the Open live app button at the top". Closing the panel returns focus to the top bar button.

### Log: rename to delivery periods and settlement statements
- Tables `settlement_hours` and `settlement_runs` became `delivery_periods` and `settlement_statements`. `delivery_hour` became `period_start` plus `period_end` (check constraint end > start), `settlement_hour_id` became `delivery_period_id`, `run_version` became `statement_version`, and the index is `ux_settlement_statements_period_source_file`.
- Routes are `/settlement-statements`, `/settlement-statements/{id}` and `/settlement-statements/{id}/revisions`. JSON fields: `periodStart`, `periodEnd`, `deliveryPeriodId`, `statements`, `statementVersion`, `statementCount`.
- The API refuses a period that does not start on the hour or is not one hour long (422); a new Api test covers the length. The Domain engine and golden fixtures are unchanged.
- Migrations were regenerated (create tables, then the unique index as a second migration so the start-state patch can still remove it). `start-state.patch` was regenerated. The red-green check passes with the same five failing checks.
- The page, the lesson text, the Guided hints, the troubleshoot text and the card use the new words. Checked in a browser on a throwaway database: settle, two corrected-file clicks (second is a repeat), counts strip and comparison table all show the new names.
- Anyone with an older practice database must recreate it (`docker compose down -v && docker compose up -d --wait`).

### Log: database port 55432, keys first in the data model
- The lab database now listens on host port 55432 (was 5432) so a learner's own PostgreSQL does not collide. Changed in `docker-compose.yml`, `appsettings.Development.json`, `LabDbContextFactory`, the README, the troubleshoot text and the verify help in `lesson_tools.py`. The database must be recreated once (`docker compose down -v && docker compose up -d --wait`).
- The data model lists a table's keys first (primary, then foreign), then the other columns.

### Log: student mode and the plan for the first online release
- `scripts/student-mode.py` runs the lesson zip on its own database (55442) and app port (5300). It refuses to start or stop while the app is running, because deleting a running copy's folder crashes it.
- Decision: the first online release is a download site (static page and zips), not a hosted app. Next: owner pushes and does the cold run at each help level.

### Log: CI actions
- `actions/checkout` v4 to v7 and `actions/setup-dotnet` v4 to v6 (both Node 24), to end the Node 20 deprecation notice. The run on the old versions was green (`build-and-test` and `lesson-check`). The first run on the new versions is not yet seen.

### Log: live app as a sender and a receiver
- The live app now has two panels. **1. Meter data sender** (external system): the period, account and node, a table of the files it has emitted (file, type, total MWh, status "Not sent" or "Sent n times"), a fold with the selected file's 12 readings (shown to four places, with the total), and one button: send the selected file. (A second "reply is lost, so the sender retries" button was built, then removed: it did the same as clicking twice.) **2. ETRM settlement receiver** (your application): the delivery period (plain text, or a dropdown when several exist), the last file received, the statements list with state chips, the row counts, the requests fold and the latest notification. The comparison table and per-statement readings stay below.
- Backend: `sender.meter_files` table and migration `AddSenderMeterFiles`; `GET /sender/files`, `POST /sender/files/{fileId}/send`; an optional `sourceFileId` on the first settle request; Start again resets the sender's counts. Five new Api tests; the data model test now expects `sender.meter_files`.
- The Data model tab shows the sender's table with a note that it is not part of the ETRM. `DataModelDescriber` prefixes a schema when one is set.
- `start-state.patch` regenerated (it also edits the new migration's designer file, which would otherwise name the index). Lesson text, the Task and Verify steps and the Scenario now say who sends the file.
- Checked in a browser on a throwaway database (finished solution): send original, send corrected, send again ("already received, returned v2"), sender counts 1 and 4, corrected-before-original is refused with a clear message.

### Log: the original file is sent once
- After the receiver has settled the period from the original file, the sender's table marks it Delivered, its radio is disabled, and the selection moves to the corrected file. A line under the table says why. Checked in a browser on a throwaway database. The out-of-order case (an older file with a new id arriving later) is recorded as an open item in docs/04.

### Log: the retry button is removed
- The sender has one Send button. The Reproduce note now says that sending the same file twice is what a sender does when it retries after a timeout. The lesson text no longer mentions the second button.

### Log: the corrected file waits for the original
- The corrected file's radio is disabled, with "Send the original first", until the receiver has settled the period from the original. The selection follows. The refusal message in the code stays as a backstop only.
- The receiver intro now says it "automatically settles" the account. The comparison table moved into the receiver panel and the short statements list was removed.

### Log: the requests fold moved to the arrow
- "The requests the Send button makes" is now "What travels from the sender to the receiver", a fold under the arrow between the two panels. It is the receiver's own routes that carry the file, not a request the settlement engine makes (the engine is code inside the receiver).

### Log: Live app renamed Simulator
- The panel, its button and all learner text, hints and tool messages say "Simulator" or "the simulator" instead of "live app". Internal ids are unchanged. Older log lines above keep the old name. Note the clash with the sibling project etrm-simulator, recorded in CLAUDE.md and docs/04.

### Log: four wording changes from an outside review
- Chips: Original, Revised (was Delta), Duplicate. Last column: "Change" (was "v2 vs v1"). Sender status: Available, Delivered, "Delivered · n times". "Last received" says what happened to the file; a repeat says "Already processed ... Existing statement: vN. No new statement was created." The "What travels" fold says the sender just sends a file and the receiver exposes two routes.

### Log: Scenario states the real problem
- Scenario: summary sentence ends with "a retry of the same file must not produce another"; new "The problem" and "Why this happens" sections (idempotency named); "The engineering problem" now includes recognising an already processed file; "Idempotent" added to Terms. Ticket: "the run that file already produced" became "the statement"; one assumption line (source file id unique within the sender).

### Log: Simulator restyle, summary strips and notification corners
- Styling only, in `theme.css`, scoped to the drawer: a 2px ink rule under the header, ink card edges, one corner scale (8px cards, 6px buttons and tables, 2px tags and chips), one small-label style (12px mono caps), an ink rule above the Net settlement row, a soft grey selected file row, and a pale red tint (not a solid block) for a Duplicate chip or a red notification. The Latest notification box is clipped to its rounded corners.
- Period/account/node (sender and receiver) and each statement's source file and recorded time are label-above-value strips (`strip` and `kv` in `index.html`). Labels are "Period (UTC)" and "Recorded (UTC)", and the recorded time drops its microseconds.
- Checked in a browser on a throwaway database at desktop width. The duplicate look was checked by adding the chip and notification by hand. Phone width and the real duplicate state are not seen. Commits `8c010d2` and `aef77be`.
