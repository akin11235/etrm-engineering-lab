# The learner experience

**Status:** built and working for lesson 8. **Written 2026-12-26 from the code as it stands.** No learner has done a cold run yet, so
nothing here has been tested on a person. The earlier version of this file was a design written before anything was built. It described
`lesson start 8` and a read-only state panel. Neither exists. The old clickable picture,
[lessons/008-late-meter-data/author/mockup.html](../lessons/008-late-meter-data/author/mockup.html), shows that earlier design, not the
built page.

How the environment is built is in [03-environment.md](03-environment.md). Why things are the way they are is in
[04-decisions-and-risks.md](04-decisions-and-risks.md).

## One lesson, three steps

| Step | What the learner does | Where |
|---|---|---|
| **Understand** | Reads the situation, the problem and why it happens | The Scenario and Task tabs |
| **Engineer** | Reproduces the bug in the Simulator, then changes the code in their own editor | The Simulator panel, the Engineer tab, their editor |
| **Prove** | Runs the eleven checks until they all pass | The Verify tab and a terminal |

## What the learner needs

The .NET 10 SDK, Docker installed and running, git (only for the save and restart commands) and a browser. The lesson is a zip.
Today `python3 scripts/lesson_tools.py package` builds it. The download site will host it later.

The zip is the finished system with the lesson's fix removed, so the bug is present. It leaves out the solution, the lesson's tests,
the author folder and the patch. The help levels in a download are the ones chosen when it was packaged, and the zip's own README
lists them.

## Starting

In a terminal in the unzipped folder (the one that holds `docker-compose.yml`):

```bash
docker compose up -d --wait
dotnet run --project src/EngineeringLab.Api
```

Then open http://localhost:5254/. The first start on a new database prints a `fail:` line that mentions `__EFMigrationsHistory`. That
is normal, and the zip's README says so. If a port is busy or a database is left over from an earlier attempt, the Troubleshoot tab
and the README give the fixes.

For the author, `python3 scripts/student-mode.py` does this from the repo: it builds the zip, unpacks it into its own folder and
runs it on its own ports (database 55442, app 5300), so it cannot clash with the admin copy. See the two-environments entry in
[04-decisions-and-risks.md](04-decisions-and-risks.md).

## The lesson page

| Tab | Purpose |
|---|---|
| **Scenario** | A one-sentence summary, the business situation, the problem, why it happens (it names idempotency), and the terms |
| **Task** | The ticket (LAB-0801) as a short numbered list, with the assumption that a source file id is unique within the sender |
| **Engineer** | The help level, and the hints for it |
| **Verify** | The command that runs the eleven checks, and the same checks to do by hand in the Simulator |
| **Data model** | The tables and how they relate, read from the running database |
| **Troubleshoot** | Setup fixes, and how to start over |

A rail on the left lists the lessons, and a strip under the top bar lists the lessons of the current part.

## The Simulator

**Open simulator** shows a panel: a side panel on a desktop, a bottom sheet on a phone. It shows two systems, so the learner can
see what is really going on. It has a "Reproduce the problem" fold with the three steps, then:

1. **Meter data sender** (an external system). A table of the files the provider has emitted, with type, MWh and status. There is
   one **Send selected file to the receiver** button. The original file can be sent once. The corrected file is disabled until the
   original has been delivered. A fold shows the twelve readings of the selected file, and a line shows the sender's own database
   counts.
2. **What travels from the sender to the receiver.** A fold that shows the two requests the page makes, and says the receiver, not
   the sender, decides what to do with a file.
3. **ETRM settlement receiver** (the learner's application). It settles each delivered file automatically. It shows the delivery
   period, a "Last received" line that says what the receiver did with the last file, a table that compares the statements line by
   line (v1 Original, v2 Revised, and a Change column), a card per statement, the database row counts, and the latest notification.

A log at the bottom lists the last ten requests. **Refresh** re-reads everything, and is needed only if the data changed outside the
page. **Start again** deletes the practice data, after a confirmation, so the lesson can be repeated.

### The three steps to reproduce

1. Send the original file. The receiver makes statement v1, net settlement 4,000.
2. Send the corrected file. It makes v2, net 4,200, a change of +200.
3. Send the corrected file again. With the starting code, a third statement appears. That is the bug. After the learner's fix, the
   same step says "Already processed: source file X has already been processed. Existing statement: v2. No new statement was
   created."

The Simulator shows state, not a verdict. It does not say whether the learner has passed. That is the job of the checks.

## Changing the code

This is the engineering work, in the learner's own editor. The learner investigates with the hints and the Data model tab, finds
that one source file can make more than one statement, and fixes it. A good fix makes the database enforce one statement per source
file, which needs a migration, and also holds when the same file arrives twice at once. The learner stops the app, rebuilds, starts
it again and repeats the three steps.

Help comes in three levels, chosen on the Engineer tab:

| Level | Help | What the learner gets |
|---|---|---|
| **Guided** | Most | Step-by-step hints |
| **Standard** | The default | A smaller set of hints, kept in the app |
| **Senior Dev** | Least | Their own ticket and almost no hints |

Hints are written so they do not give away the finished solution.

## Proving it

With the app running, in a second terminal:

```bash
dotnet lessons/008-late-meter-data/verify/verify.dll
```

It sends real requests to the running app and prints PASS or FAIL for each of eleven checks. Checks 1 to 6 are existing rules and
pass before the learner changes anything. Checks 7 to 11 are the new rule:

| # | What it checks |
|---|---|
| 7 | Send the original, then the corrected file twice: two statements, never a v3 |
| 8 | The repeat answers 200, not 201, with the existing statement |
| 9 | The same source file id with a changed reading answers 409 and makes no statement |
| 10 | The same file with its readings in a different order is the same file (200) |
| 11 | Twenty copies of one file sent at once: exactly one 201, every answer 200 or 201 |

The learner is done when all eleven pass. The learner does not receive the lesson's own test project, so the checks, not
`dotnet test`, decide.

## Keeping work and starting over

The zip's README documents three commands. Nothing is ever deleted:

```bash
dotnet tools/lesson.dll save       # keep a copy of the work so far
dotnet tools/lesson.dll restart    # keep the work, then give a fresh starting point
dotnet tools/lesson.dll attempts   # list the attempts
```

These are described in the README. They were not run in the session that rewrote this file.

## Planned: browser exercises (not built)

Everything above is the **local** experience: a download, run on the learner's machine. That is the only mode that exists. A second mode is planned for lessons that need only code and tests (Tier 1 in [02-curriculum.md](02-curriculum.md)). It is not built, and it waits for the download pilot and a spike. The intended shape:

1. The learner opens the exercise in the browser, with nothing to install.
2. They read the scenario and the ticket, then edit a short piece of C# in an editor in the page.
3. They press **Run tests** and see compile errors and test results in business terms. A reset button restores the starting code.
4. The tests stay out of the learner's sight where the design allows it. Whether they can is an open question.

The lesson structure is the same in both modes: understand, engineer, prove. The tier (which says what a lesson needs to run) is for authors and is never shown to a learner. A learner sees only whether a lesson runs "in your browser" or "on your machine". Lesson 8 does not depend on any browser exercise and must work for a learner who has done none.

## What the learner never sees

The finished solution, the author folder, the lesson's tests, the start-state patch, and the spoiler terms listed in the lesson's
`author/lesson.json`. The export check fails if one of them appears in the learner's files.

## Context for a newcomer

A learner new to the field needs more than figures. Each lesson gives a one-sentence plain-English summary, the business situation,
the problem and the constraints written for someone who has never worked in energy, and short definitions of the terms (day-ahead,
real-time, imbalance, restatement, statement version, net settlement, idempotent). General definitions come from general
knowledge. How a real operator treats revised meter data is unchecked and must be verified against its published rules before the
lesson text is released.

## Worked example: lesson 8

Its story, figures, tests and solution are in [the lesson card](../lessons/008-late-meter-data/author/card.md), and the build steps
are in [the build plan](../lessons/008-late-meter-data/author/build-plan.md). Those files are for the author and are never given
to a learner.

## Open questions

- The cold run at each help level has not been done. The "Starting" and "Changing the code" steps are the likeliest places to lose
  a learner.
- The Simulator's look for a real duplicate (with the starting code) has not been seen since the restyle. It was checked with a
  hand-added chip and notification.
- The layout on a phone has not been checked, and the Engineer tab is slightly too wide at 390px.
- Where do term definitions live so every lesson reuses them?
- A Reflect step after the checks pass is planned and not built.
