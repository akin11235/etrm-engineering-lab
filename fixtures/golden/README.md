# Golden fixtures

Inputs and expected outputs of the settlement engine. The C# engine must reproduce every case exactly.

**These files belong to this repo.** They were first exported in December 2026 from the engine of a separate
Python simulator, and copied here. This repo no longer depends on that simulator. Their `generated_by` field still names
the original script, as a record of where they came from.

Change an expected value only with a stated reason, recorded in `docs/04-decisions-and-risks.md`. Once the C# engine
exists, its tests are the check on these files.

| File | Contents |
|---|---|
| `settle_hour_scenarios.json` | The five engine lessons and the slot-pricing cases (11 cases, one an expected error) |
| `settle_hour_real_days.json` | Every hour (24) of three real IESO days, settled hour by hour with the same rules (72 cases) |
| `restatement.json` | A meter revision and the restatement delta (+200.00) |
| `is_scheduled.json` | The day-ahead clearing rule as a table (20 rows) |

**Reading them.**
- Amounts are JSON **strings**, never numbers, so no precision is lost. Parse them as `decimal` and compare as decimals:
  `"4000.0000"` and `"4000"` are the same amount.
- A case has `input` and either `expected` (a statement) or `expected_error` (the engine must refuse).
- `apply_scheduling: true` means the input trades are *all* trades for the hour, and only those that clear the
  day-ahead auction (see `is_scheduled.json`) go into settlement. `expected_scheduled_trade_ids` lists them.
- Rounding: money is rounded to four decimal places, half up. The engine rounds each charge, then the net.
- Timestamps are ISO 8601. The real-day hours use the IESO hour-ending clock at a fixed UTC-5.

**Not covered yet.**
- A half-way rounding value. Changing the rounding mode from half away from zero to half to even changes no result, so the rule is untested.
- A trade whose limit equals the clearing price, inside a settlement case. Only the clearing table covers that boundary.
- A price correction (pilot 1). No fixture exercises it. The only restatement here is a meter revision.
- Risk limits and concurrent trades (pilot 3). The reference system has no limits yet.
