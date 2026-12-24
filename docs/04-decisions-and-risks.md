# Decisions, open questions and risks

Status of the whole project lives here. Add a line when you decide something someone might undo.

## Where things stand

Concept, plus a skeleton of the C# reference system (moved here from `energytrade`). It is on GitHub (private) and CI passes, since 2026-12-23. Projects and namespaces are `EngineeringLab.*`. A mockup of the lesson 8 experience is in `lessons/008-late-meter-data/author/`. The hourly settlement engine is ported (`Domain/Settlement`) and reproduces all 83 settlement cases, the restatement delta and the day-ahead clearing table from the golden fixtures. There are no lessons. The next step is the audit spine pilot 1 needs: versioned prices, stored run inputs and run ids, a price-correction fixture, then the ledger and restatement. Sign-in follows. A guided tour of what exists is in `06-tutorial-whats-in-the-lab.md`.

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
- **The lesson page has three tabs (Scenario, Engineer, Verify) and a slide-out drawer called "The app"** (owner, 2026-12-24). The app is where the learner reproduces the bug and later checks the fix, so it is one place, not two tabs. It docks on the right on screens 1100px or wider (the page makes room), and is a sheet along the bottom below that. The learner can drag its edge to resize it, and the size is remembered. The data model lives on the Engineer tab. The duplicate-file rule is discovered in the app, then stated in Engineer and Verify. The product-level format (Understand, Engineer, Prove) is unchanged: Verify is only the page tab that carries the Prove step.
- **A permanent but collapsible "Lessons" rail lists all 27 lessons by Part** (owner, 2026-12-24). Built lessons are dark with a "You are here" tag on the open one; unbuilt ones are grey and are not links. It is open by default on screens 1400px or wider and folded below that. Folded, it stays a full-height 44px strip with an arrow icon and the word Lessons, not a floating button. The learner's choice and which Parts are open are remembered. Lesson 28 is left out because it is out of scope. The list is `wwwroot/lessons.json`, and `lesson_tools.py check` fails if it drifts from `docs/02-curriculum.md` or marks a lesson built without a `lessons/` folder.
- **The lesson does not say which file to change** (owner, 2026-12-24). Finding where a corrected file is handled is part of the skill, as it is in a real office, so the ticket names only the four projects and what each is for. Do not add "edit this file" to the ticket, the page or the hints. The line to hold: help with **friction** that teaches nothing (how to create a migration, which command to run, a port that is busy), never with **where to look** or **what the answer is**.
- **Skill levels change the help, not the lesson** (owner, 2026-12-24). A lesson has one reference system and one story. Levels differ only in how much help there is: the starting code, the ticket's detail, the hints, and the extra checks. Names: Guided, Standard and Senior Dev (owner, 2026-12-24). Not built yet: the owner will say when to proceed.
- **Curriculum groups are called "Part", not "Level"** (owner, 2026-12-24), so "level" can mean only the help level (Guided, Standard, Senior Dev). Do not use "tier" (it suggests paid plans), "stage" or "phase" (see the vocabulary rule).
- **One folder per lesson, with an `author/` subfolder.** Everything for a lesson lives in `lessons/<number>-<name>/`. The `author/` folder holds the design card and the solution notes. The export of a learner's starting repo leaves out `author/`, `tests/` and `patch/`, and the red-green check in CI fails if any of them appears in the export.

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
