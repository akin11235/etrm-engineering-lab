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
| 0 | Nothing | **The lesson card:** the story, the numbers (100 revised to 104, 4,000 to 4,200, +200), what is broken at the start, what the learner must achieve, the request and response format, and the test names | The owner approves the card | Drafted, waiting for review |
| 1 | PostgreSQL through EF Core, a migration for stored runs, a Testcontainers test setup | "Look at the tables" section: how to open the database and what a run row holds | The migration builds a database from empty, and a test saves and reads a run | Not started |
| 2 | `POST` an hour's inputs: run the engine, store run 1 with a snapshot of its inputs | The state view shows run 1 (the "At the start" mockup state), and curl commands in the lesson text | The API returns the 4,000 statement from the fixture | Not started |
| 3 | The naive revision endpoint: creates run 2 from run 1's stored inputs, and creates another run each time it is called | The "After" state of the view, and lesson text that tells the learner to submit the same file twice and watch | One test shows run 2 at +200. One shows the duplicate bug: the file sent twice creates two runs | Not started |
| 4 | The read-only state view, a plain static page served by the API, growing from steps 2 and 3 | It becomes the page the learner uses, matching the mockup | The owner opens it and compares it with the mockup | Not started |
| 5 | The verification tests (`Lesson08...`) and the reference solution | The Prove step text, with test names that state business outcomes | Red-green: tests 7 to 9 in the card fail on the starting state and pass on the solution, and tests 1 to 6 pass on both. The export of the starting repo contains no `author/`, `tests/` or `patch/` | Not started |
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

## Log

### Step 0: the lesson card (2026-12-23)

**Built:** `card.md`, the design of the lesson. No code.
**Why:** so the story, the contract and the tests are agreed before anything is built that depends on them.
**Changed from the outline:** the rule "a revision with a non-higher version is refused" was dropped from the learner's rules. The server assigns versions, so a revision can never carry a lower one. The engine's own guard stays and is already tested.
**Moved:** the card first went in `docs/lessons/`, then into this folder. The mockup moved here too. Both are author-only.
**Open:** how the duplicate hurts (count runs, or add an adjustments ledger), whether runs carry a clock time, and hints for a stuck learner. See the card.
