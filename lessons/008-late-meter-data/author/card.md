# Lesson 8 card: revised meter data after settlement

**For:** the lesson author, not the learner. This card says what is broken at the start and what the fix looks like, so the `author/` folder must never be shipped in a learner's starting repo. The learner-facing text is `../requirements.md`, written later from this card. The build steps and their status are in [build-plan.md](build-plan.md), and the picture of the target is [mockup.html](mockup.html).

**Status:** draft for approval (step 0). **Level:** 2, market operations and settlement. **Pilot:** 2.
**Unchecked:** how a real market operator accepts and restates revised meter data. The figures come from this repo's golden fixtures, which mirror a simulator whose rules were never checked against the operator's.

## One sentence

The meter said 100 MWh and we were billed on it. A corrected file now says 104. The system must record a second statement without touching the first, and must not record it twice if the same file arrives again.

## Business situation

The hour is 14:00 UTC on 15 July 2026, for account ACCT-TOR at node TORONTO-ZONE. The account bought 100 MWh day-ahead at a price of 40. Settlement ran on a meter reading of 100 MWh, so the bill was 100 x 40 = **4,000** and nothing was owed on imbalance.

Later a corrected meter file arrives: the reading is **104 MWh**. The account used 4 MWh more than it scheduled, and that is charged at the real-time price of 50. That adds 4 x 50 = 200, so the new total is **4,200** and the adjustment is **+200**.

Corrected files are sometimes sent more than once, for example when a sender retries after a timeout.

## Engineering problem

Accept a corrected file, store a new settlement statement for the hour with the next version number, and report the adjustment. The first statement must remain exactly as it was, because it may already have been invoiced and an auditor will ask what the system said and when. A file that arrives twice must change nothing the second time.

## Constraints

- A revision creates a new statement. An earlier statement is never changed or deleted.
- Each statement keeps the exact inputs it used, so it can be reproduced later.
- The same file, sent again, leaves the system as it was and returns the original result.
- The same file id with different readings is refused, not quietly overwritten.
- A file without exactly 12 five-minute readings is refused and changes nothing.

Versions are assigned by the server, so a revision can never carry a version that is not higher. The engine still guards this (`CalculateRestatementDelta`) and that guard is already tested.

## Terms the lesson uses

Day-ahead, real-time, imbalance, restatement, statement version, net settlement, **idempotent** (doing it twice has the same effect as doing it once) and **source file id** (the sender's name for the file, used to recognise a repeat).

## The starting system

Built by the author and given to the learner:

- the settlement engine (exists today);
- PostgreSQL storage for statements, with each statement's input snapshot (steps 1 to 3);
- `POST /settlement-statements` to settle an hour and store statement 1;
- `GET /settlement-statements/{deliveryPeriodId}` to read the statements;
- `POST /settlement-statements/{deliveryPeriodId}/revisions`, which **works but is naive**: every call creates the next statement.

**The bug.** Send the same corrected file twice. The system creates statement 2 and then statement 3. Statement 3 has the same figures as statement 2, so a second corrected statement would be issued. A learner finds this by trying it, not by being told.

## The contract (draft, to be fixed in steps 2 and 3)

Amounts are decimal strings, as in the fixtures. Times are ISO 8601.

| Call | Success | Refusals |
|---|---|---|
| `POST /settlement-statements` with `accountId`, `nodeId`, `periodStart` and `periodEnd`, `trades`, `daPrice`, `rtPrice`, `meterIntervals` (12) | `201` with `deliveryPeriodId` and statement 1 | `422` if not 12 readings, with the engine's message, or if the hour does not start on the hour. `409` if that account, node and hour is already settled |
| `GET /settlement-statements/{deliveryPeriodId}` | `200` with every statement: version, source file id, net settlement, restatement delta | `404` unknown id |
| `POST /settlement-statements/{deliveryPeriodId}/revisions` with `sourceFileId` and `meterIntervals` (12) | **first time:** `201` with the new statement and its delta. **repeat of the same file:** `200` with the existing statement | `409` same file id, different readings. `422` not 12 readings. `404` unknown id |

## What done looks like: the verification tests

All through the API and the database, so any valid solution passes. Names state business outcomes.

| # | Test | At the start |
|---|---|---|
| 1 | Settling an hour stores statement 1 with a net settlement of 4,000 | passes |
| 2 | A corrected file creates statement 2 with a net settlement of 4,200 and a restatement delta of +200 | passes |
| 3 | Run 1 is unchanged after the revision | passes |
| 4 | Each statement keeps the readings it used | passes |
| 5 | A file with 11 readings is refused and nothing is stored | passes |
| 6 | A revision for an unknown hour is refused | passes |
| 7 | The same corrected file sent twice leaves exactly two statements | **fails** |
| 8 | The repeat returns the original statement 2 and its delta, not a new statement | **fails** |
| 9 | The same file id with different readings is refused and changes nothing | **fails** |

The learner is done when 7 to 11 pass and 1 to 6 still do. The red-green check (step 5) confirms 7 to 11 fail on the starting state and all eleven pass on the solution. Check 11 is a burst of twenty copies at once, five times: a failure proves the code is unsafe, a pass is strong evidence, not proof.

## The reference solution (author only)

A unique constraint on the pair (delivery period, source file id), and a lookup before creating a statement. If the pair exists with the same readings, return the stored statement. If it exists with different readings, refuse. Compare readings by interval start, not by position or text. Creating the run and recording the file id happen in one transaction, so a failure part way leaves nothing behind.

## Engineering discussion (the last step of the lesson)

- Why a client-supplied file id, and what else could identify a repeat (a hash of the content, a sequence number). What each gets wrong.
- Why the second response is `200` and not `201`, and why a conflict is `409`.
- A check followed by an insert can race when two copies arrive at the same moment. The unique constraint is what makes it safe. The tests here are sequential. Testing the race needs a deterministic harness and is left for lesson 25.

## How the learner meets each part (lock step with the build)

| Learner step | What they use | Built in |
|---|---|---|
| Understand | the lesson text and the state view at its "start" state: statement 1 only | steps 0 and 2 |
| Engineer: investigate | curl or the OpenAPI page, the state view, the database tables | steps 1 to 4 |
| Engineer: reproduce the bug | send the same file twice and watch the state view show statement 3 | step 3 |
| Engineer: fix | the code, in their own copy | step 5 |
| Prove | `dotnet test --filter Lesson08` and the state view at its "after" state | step 5 |

## Open questions

1. **How the duplicate hurts.** The card counts statements: a duplicate makes a third statement and a second corrected statement. The alternative is a small adjustments ledger that shows money posted twice, which adds a table and belongs with the ledger work. I recommend counting statements for this lesson.
2. **A clock.** If statements get a recorded-at time, it must come from a fixed clock in tests. Leave it out until a lesson needs it.
3. **Hints.** A short ladder of hints for a stuck learner. Decide after the first cold run.
