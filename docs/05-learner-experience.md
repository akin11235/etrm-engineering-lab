# The learner experience

**Status:** design. A clickable mockup of lesson 8 is in [lessons/008-late-meter-data/author/mockup.html](../lessons/008-late-meter-data/author/mockup.html): open it in a browser. None of this is built yet.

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
- **At the start it shows only what exists.** In lesson 8 that is statement v1 and the fact that a corrected meter file has
  arrived. Run v2 is not shown, because producing it is the task.
- **After the learner's code runs it shows what that code produced,** right or wrong. A wrong answer shows too.
- **It never carries the expected result,** and test names do not carry the expected figures.

## Context for a newcomer

A learner new to the field needs more than figures. Each lesson gives:

- a one-sentence plain-English summary at the top;
- the business situation, problem and constraints, written for someone who has never worked in energy;
- short definitions of the terms the lesson uses (day-ahead, real-time, imbalance, restatement, statement version, net
  settlement for lesson 8).

General definitions are written from general knowledge. How a real operator treats revised meter data is unchecked and
must be verified against its published rules before lesson text is released.

## Worked example: lesson 8

The first lesson built is lesson 8, revised meter data after settlement. Its story, figures, request and response format, tests and solution are in
[the lesson card](../lessons/008-late-meter-data/author/card.md). A clickable picture of the experience is in
[the mockup](../lessons/008-late-meter-data/author/mockup.html), and the build steps are in
[the build plan](../lessons/008-late-meter-data/author/build-plan.md). Those files are for the author and are never given to a learner.

## Open questions

- Where do term definitions live so every lesson reuses them?
- How does the viewer reach each learner's own database in a hosted workspace?
