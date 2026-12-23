# The learner experience

**Status:** design. A clickable mockup of lesson 8 is in [mockups/lesson-08-experience.html](mockups/lesson-08-experience.html): open it in a browser. None of this is built yet.

This describes what a learner sees and does in one lesson. How the environment is built is in
[03-environment.md](03-environment.md).

## One lesson, three steps

| Step | What the learner sees | What they do |
|---|---|---|
| **Understand** | A one-sentence summary, then the business situation, the engineering problem, the constraints and the terms used | Read |
| **Engineer** | The task as a short numbered list, their own copy of the code, the database already loaded, the lesson commands | Investigate and change the code |
| **Prove** | Test output whose names state business outcomes | Run the tests, read what is missing, fix, run again |

Throughout, a read-only state panel shows what the system holds.

## Commands

`lesson start 8`, `lesson save`, `lesson resume 8` and `dotnet test --filter Lesson08`. Start gives a clean copy. Reset
returns to the starting state and never deletes a save.

## The state panel

- **Read only.** It reads the API and database. The learner never edits it, and it is not part of what they build.
- **It shows state, not a verdict.** Pass or fail stays with the tests, which run outside the learner's workspace.
- **At the start it shows only what exists.** In lesson 8 that is run v1 and the fact that a corrected meter file has
  arrived. Run v2 is not shown, because producing it is the task.
- **After the learner's code runs it shows what that code produced,** right or wrong. A wrong answer shows too.
- **It never carries the expected result,** and test names do not carry the expected figures.

## Context for a newcomer

A learner new to the field needs more than figures. Each lesson gives:

- a one-sentence plain-English summary at the top;
- the business situation, problem and constraints, written for someone who has never worked in energy;
- short definitions of the terms the lesson uses (day-ahead, real-time, imbalance, restatement, run version, net
  settlement for lesson 8).

General definitions are written from general knowledge. How a real operator treats late meter data is unchecked and
must be verified against its published rules before lesson text is released.

## Worked example: lesson 8 (author view)

Figures from `fixtures/golden/`. The learner does not see the end result at the start.

| | Run v1 | Run v2 |
|---|---|---|
| Metered (MWh) | 100 | 104 |
| Imbalance charge (CAD) | 0.00 | 200.00 |
| Day-ahead charge (CAD) | 4,000.00 | 4,000.00 |
| Net settlement (CAD) | 4,000.00 | 4,200.00 |

The restatement delta is +200.00. Run v1 is never changed, and a revised run whose version is not higher than the
prior one is refused.

## Open questions

- Is the first viewer a generated static page or a small React app?
- Where do term definitions live so every lesson reuses them?
- How does the viewer reach each learner's own database in a hosted workspace?
