# Draft: the first Tier 1 exercise (lesson 11, settlement calculation)

**Status: a draft on paper, written 2026-12-26. Nothing is built.** No code, tests or packaging exist for it. It exists so the Tier 1 spike
([04-decisions-and-risks.md](04-decisions-and-risks.md)) has something real to test, and so the owner can judge whether a browser exercise
feels right. Read the tier definitions in [02-curriculum.md](02-curriculum.md) first.

**Numbers.** Every figure below was worked out by hand and checked two ways: the headline case is the golden case
`slots_timing_matters` in `fixtures/golden/settle_hour_scenarios.json`, which the C# engine reproduces in its tests, and the rest are
simple arithmetic checked in a script. The cases that are not in the golden fixtures are marked, and **must be run through the real engine
before the exercise is built.** Market claims are **unchecked**: how an operator actually prices imbalance by five-minute interval has not
been checked against its published rules.

## Why this exercise first

- **It is pure code.** One short method, no database, no running app. That is what Tier 1 means.
- **It reuses what exists.** The rule is already in `SettlementEngine.SettleHour` (the five-minute price branch), with tests and fixtures.
- **A plausible answer is wrong, and the learner can see why.** The obvious version passes the easy test and fails the interesting one.
- **It is small.** A learner should finish in 15 to 20 minutes, which is the point of a browser exercise.
- **Its numbers are checkable.** Lesson 5 (the 25-hour day) depends on unchecked market claims about the clock change. This one does not.

## The learner's view

**One sentence.** An hour that balances can still cost money, because the price changes while you are out of balance.

**The situation.** A factory buys 120 MWh for 14:00 to 15:00 in the day-ahead market at 40 CAD per MWh. That is a schedule of 10 MWh in each
five-minute slot. In real time the factory does not use energy evenly. It uses 5 MWh in each of the first six slots (less than scheduled)
and 15 MWh in each of the last six (more than scheduled). Over the hour it uses exactly 120 MWh, so it is perfectly on schedule.

But the real-time price is not flat. In the first half hour it is 20 CAD per MWh. In the second half hour it is 100.

**The problem.** The settlement code charges the imbalance (metered minus scheduled) at the average real-time price. The hour balances, so
the charge is 0. Finance says that is wrong: the factory was short when energy was cheap and long when it was expensive.

**The ticket.** Charge the imbalance in each five-minute slot at that slot's real-time price, and add the slots up.

**Terms.** *Scheduled*: what you bought day-ahead. *Metered*: what you actually used. *Imbalance*: metered minus scheduled. *Slot*: one of
twelve five-minute intervals in the hour. Positive money means the account owes.

### What the learner edits

One file, `ImbalanceCharge.cs`. Nothing else is visible or editable.

```csharp
public static class ImbalanceCharge
{
    /// Money owed for energy used above (positive) or below (negative) the day-ahead schedule, in CAD.
    public static decimal For(
        decimal scheduledMwh,                       // the whole hour
        IReadOnlyList<decimal> actualMwh,           // 12 values, one per five-minute slot
        IReadOnlyList<decimal> priceCadPerMwh)      // 12 values, one per slot
    {
        if (actualMwh.Count != 12 || priceCadPerMwh.Count != 12)
            throw new ArgumentException("Expected 12 five-minute values.");

        var imbalanceMwh = actualMwh.Sum() - scheduledMwh;
        var averagePrice = priceCadPerMwh.Average();
        return Math.Round(imbalanceMwh * averagePrice, 4, MidpointRounding.AwayFromZero);
    }
}
```

This is the starting state: it compiles, runs, and is wrong. The reference solution prices each slot, spreading the schedule evenly across
the twelve slots:

```csharp
var scheduledPerSlot = scheduledMwh / 12;
var charge = actualMwh.Zip(priceCadPerMwh, (actual, price) => (actual - scheduledPerSlot) * price).Sum();
return Math.Round(charge, 4, MidpointRounding.AwayFromZero);
```

### The tests (what the learner sees: names and failure messages, not source)

| # | Test name | Inputs | Expected | At the start |
|---|---|---|---|---|
| 1 | Flat prices give the same charge as one hourly price | Scheduled 108, 10 each slot (120 total), every price 90 | 1080 | Passes |
| 2 | An hour that balances still costs money when prices swing | Scheduled 120, 5 for six slots then 15 for six, prices 20 then 100 | 2400 | **Fails** (gives 0) |
| 3 | The reverse pattern earns the account money | Scheduled 120, 15 for six slots then 5 for six, prices 20 then 100 | -2400 | **Fails** (gives 0) |
| 4 | The charge is rounded to four places, halves away from zero | Scheduled 0, first slot 0.00005, the rest 0, every price 1 | 0.0001 | Passes |
| 5 | Eleven prices are refused | Eleven price values | An error | Passes |

Test 2 is the golden case `slots_timing_matters` (imbalance charge 2400, and the engine's net settlement for that hour is 7200 with the 4,800
day-ahead charge). Test 1 matches the same behaviour as the golden flat-price case (130 MWh against 120 at 90 gives 900). Tests 3 and 4 are
not golden cases: test 3 is the mirror image of test 2, and test 4 covers a gap the fixtures README lists as "not covered yet" (a half-way
rounding value, where half-to-even would give 0.0000 instead). **Tests 1, 3 and 4 as written here must be run through the real engine and
the real rounding before the exercise is built.**

Two tests fail at the start and three pass, which is the same red-green shape as lesson 8: the learner must make the failing ones pass without
breaking the others.

### Hints (three, shown one at a time)

1. Look at test 2. The hour balances (metered 120, scheduled 120). What does your code charge? What should it charge, slot by slot?
2. The price changes during the hour, so the charge has to be worked out inside each slot before you add the slots up.
3. Each slot's schedule is the hour's schedule divided by twelve. For each slot, imbalance is actual minus that share, times that slot's price.

### What the learner takes away

- Imbalance is priced when it happens. A total for the hour can hide the cost.
- An average price is not the same as pricing every slot. Averaging first throws away the timing.
- Money is `decimal`, rounded once at the end, with a stated rule.

## What it needs to run (Tier 1)

| Item | Value |
|---|---|
| Editable files | `ImbalanceCharge.cs` only |
| Fixed files | The project file, the test project (hidden source), a pinned .NET SDK |
| Needs | A compiler and the tests. No database, no network, no files outside the working folder. |
| Target | Compile and test in a few seconds, in well under 512 MB. **Unmeasured.** |

## What the spike should do with it

This exercise is the test subject for the Tier 1 execution question (a hosted runner or compiling in the browser). Measure:

1. Cold and warm time to compile and run the five tests, and memory used.
2. Whether the editable file can be sent and the results returned in the normalised shape (status, per-test result, compiler errors).
3. Whether the hidden test source stays hidden, and whether the results can be gamed. Try, against each option:
   - code that reads the test assembly or the test names and special-cases them;
   - code that exits early with success, or writes its own results file;
   - an infinite loop, a very large allocation, and a fork of many threads;
   - a network call and a file read outside the working folder;
   - a compile-time trick (a module initialiser, an assembly attribute).
4. Which of the above each option stops, and what it costs to run.

## Open questions for the owner

- Is this too easy, or the right size for a first browser exercise?
- "Slot" or "five-minute interval" in the learner's text? "Slot" is shorter.
- Should it show the learner a small table of the twelve slots as they edit, or only the test results?
- Does lesson 10 (actual versus scheduled) have to exist first? This exercise assumes the learner already knows scheduled, metered and
  imbalance. The terms box covers it briefly, but a newcomer may need lesson 10.
- Where does the author material live once it is built: `lessons/011-settlement-calculation/`, with the same author, tests and patch folders as
  lesson 8? Tier 1 would need a different export from the lesson 8 zip, because it ships to a runner, not to a learner's machine.
