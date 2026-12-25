# Tutorial: what is in the lab today

A guided tour of the code and tests that exist now, for someone new to the repo. It is also a learning exercise: each part ends with something to try.

**Written 2026-12-23, about the engine only. Later changes (2026-12-25):** the lab now also has an API, a PostgreSQL database that the API uses (host port 55432), lesson 8, the `lesson` and `verify` commands and a student-mode script. Read `docs/04-decisions-and-risks.md` for the current state. The parts below on the Domain project and the golden fixtures are still accurate.

**State as of 2026-12-23.** The lab has one working piece of domain logic, the hourly settlement engine, and a test per golden fixture case. Everything else is structure waiting for lessons. There is no database code, no lesson, no `lesson` command and no Dev Container yet.

Figures here come from `fixtures/golden/` or from running the code. Market claims are unchecked: the fixtures mirror a simulator whose rules were never checked against the operator's.

## 1. Get it running

You need the .NET SDK. `global.json` pins `10.0.116` and allows a newer feature band. Docker is only needed for the database, which no code uses yet.

```bash
cd etrm-engineering-lab
dotnet build
dotnet test            # 91 domain tests and 1 API test should pass
dotnet run --project src/EngineeringLab.Api     # then open http://localhost:5254/health
```

The health page returns `{"status":"ok"}`. That comes from the API test, which checks it. I did not start the server for this tutorial.

**Try it.** Run `dotnet test` and read the summary line. Then run `dotnet test --filter "FullyQualifiedName~scenario_4"` and see how many tests are selected.

## 2. The map

```
EngineeringLab.slnx            the solution: six projects
global.json                    pins the SDK version
Directory.Build.props          settings shared by every project
docker-compose.yml             a local PostgreSQL (host port 55432)
.github/workflows/ci.yml       restore, Release build, test on every push
fixtures/golden/               the expected results the engine must reproduce
src/
  EngineeringLab.Domain/       business rules: settlement lives here
  EngineeringLab.Application/  use cases and ports (empty so far)
  EngineeringLab.Infrastructure/  EF Core, adapters (empty so far)
  EngineeringLab.Api/          the web app: one health route
tests/
  EngineeringLab.Domain.Tests/ fixture tests for the engine
  EngineeringLab.Api.Tests/    one test: /health returns ok
docs/                          product, curriculum, environment, decisions, this tutorial
```

### The dependency rule

Read the `ProjectReference` lines in the `.csproj` files and you get this:

```
Api  ->  Application  ->  Domain
Api  ->  Infrastructure  ->  Application
```

The Domain references nothing. It cannot touch a database, a file or the web, so its logic can be tested with plain objects. Application and Infrastructure currently hold only their project files.

### Shared settings

`Directory.Build.props` applies to every project: `net10.0`, nullable reference types on, **warnings are errors**, and the `latest-recommended` analyzer level. That is why the code has things like `ArgumentNullException.ThrowIfNull(...)` and explicit `CultureInfo.InvariantCulture`: the analyzers would otherwise fail the build.

**Try it.** Add an unused variable to `Models.cs` and run `dotnet build`. Because warnings are errors, expect the build to fail. (I did not run this one.)

## 3. The API

`src/EngineeringLab.Api/Program.cs` is 17 lines:

- it registers OpenAPI and, in Development only, maps the OpenAPI document;
- it maps `GET /health` to `{ "status": "ok" }`;
- it ends with `public partial class Program;`, a trick that lets the test project start the whole app in memory (`WebApplicationFactory<Program>`).

`HealthTests.cs` creates that in-memory app, calls `/health` and checks for 200 and `"ok"`. No server is started and no port is used.

## 4. The settlement engine

Open `src/EngineeringLab.Domain/Settlement/`. Two files, about 190 lines.

### 4.1 The data: `Models.cs`

| Type | What it is |
|---|---|
| `Trade` | A trade for one hour. Volume is always positive. `Side` (buy or sell) gives `SignedVolumeMwh`: positive for a buyer, negative for a seller. `Instrument` is `DaPhysical` or `FinSwap`. |
| `LmpPrice` | A price in CAD per MWh with three parts: energy, congestion and losses. `TotalLmp` adds them. |
| `MeterInterval` | One five-minute meter reading. Twelve make an hour. |
| `HourlySettlementStatement` | The result: scheduled and metered MWh, imbalance, prices, the three charges, the swap result and the net. |
| `InvalidSettlementInputException` | Thrown when the inputs cannot be used. |

They are C# `record`s: immutable, with value equality. A statement cannot be edited after it is made, which suits a financial record. All amounts are `decimal`.

### 4.2 The calculation: `SettlementEngine.SettleHour`

Two-settlement means you pay for what you scheduled the day before, then settle the difference against what really happened. The method does five things, in order:

1. **Check the input.** Exactly 12 meter intervals, or it throws `Incomplete metering data: expected 12 five-minute intervals, got N`.
2. **Day-ahead position.** Sum the signed volumes of the day-ahead trades. The charge is that volume times the day-ahead price.
3. **Metered volume and imbalance.** Sum the 12 readings. Imbalance is metered minus scheduled.
4. **Imbalance charge.** With one hourly real-time price: imbalance times that price. With twelve five-minute prices: price each slot's deviation separately and add them up.
5. **Swaps.** Each swap pays its signed volume times (real-time price minus the fixed strike). That result reduces what is owed.

The net is `day-ahead charge + imbalance charge - swap result`. **Positive means the account owes.**

### 4.3 Worked examples, checked against the fixtures

**Meter revision (`scenario_4`).** Day-ahead 40, real-time 50, a 100 MWh day-ahead buy.

| | Run v1 | Run v2 |
|---|---|---|
| Metered | 100 MWh | 104 MWh |
| Imbalance | 0 | 4 MWh |
| Day-ahead charge | 100 x 40 = 4,000 | 4,000 |
| Imbalance charge | 0 | 4 x 50 = 200 |
| **Net** | **4,000** | **4,200** |

The restatement delta is 4,200 - 4,000 = **+200**.

**Heatwave with a swap (`scenario_1`).** Day-ahead 40, real-time 90, a 100 MWh buy, metered 115, and a 15 MWh swap struck at 45.
Day-ahead charge 4,000. Imbalance 15 x 90 = 1,350. Swap result 15 x (90 - 45) = 675, which reduces the bill. Net 4,000 + 1,350 - 675 = **4,675**.

**A seller (`scenario_2`).** A generator sells 50 MWh day-ahead and delivers only 30. The day-ahead charge is -2,500: a negative amount means we are owed. The 20 MWh shortfall is bought back at 120, a charge of 2,400. Net **-100**.

**A negative price (`scenario_3`).** 20 MWh scheduled, 32 used, and real-time is -15. The 12 MWh of extra use earns 12 x -15 = -180. Net 200 - 180 = **20**.

**Timing matters (`slots_timing_matters`).** 120 MWh scheduled, so 10 MWh per five-minute slot. The load is short early (5 MWh a slot, six slots) when the price is 20, and long late (15 MWh a slot, six slots) when it is 100.
Early: 6 x (5 - 10) x 20 = -600. Late: 6 x (15 - 10) x 100 = +3,000. The hour balances at 0 MWh, yet the imbalance charge is **+2,400**. With one hourly price that would be 0.

### 4.4 Three decisions in the code

- **`decimal`, never `double`.** Binary floating point cannot store 0.1 exactly. Money must be exact.
- **Rounding is half away from zero, to four places,** applied to each charge and then to the net. It is `Math.Round(value, 4, MidpointRounding.AwayFromZero)`. C# rounds half to even by default, so the mode is stated.
- **The idempotency key** is `account:node:hour:vN`, for example `ACCT-TOR:TORONTO-ZONE:2026-07-15T14:00:00+00:00:v1`. A repeated request has the same key, so a duplicate can be recognised. The date format string is chosen to match the simulator's output exactly.

### 4.5 Which trades count: `IsScheduled`

A day-ahead buy clears if its limit price is at or above the day-ahead **energy** component (not the total price). A day-ahead sell clears if its limit is at or below it. Swaps are financial and always count. In the real-day cases the test applies this filter first. Only 3 of the 72 hours have trades.

### 4.6 Restatement: `CalculateRestatementDelta`

Given a prior and a revised statement, it returns the difference in net settlement. It refuses a revised statement whose run version is not higher, because a restatement must supersede an earlier run, never overwrite it.

## 5. The tests

### 5.1 What each file does

| File | Role |
|---|---|
| `GoldenFixtureTests.cs` | The fixtures exist and are well formed (case counts, amounts as strings, restatement delta 200, swaps in the clearing table). 5 tests. |
| `Golden.cs` | Finds `fixtures/golden` by walking up to `global.json`, parses the JSON, maps it into domain records and runs the engine for one case. |
| `SettlementGoldenTests.cs` | One test per fixture case, plus the restatement tests and the clearing table. |

The Domain project never parses JSON. Reading fixtures is a test concern, in line with "ingestion is separate from calculation".

### 5.2 The shape of a test

`SettlementGoldenTests` uses an xUnit `[Theory]` with `[MemberData]`. The data method lists every case id in a fixture file, and xUnit makes **one test per id**. A failure reads like `Scenario_case_reproduces_the_golden_result(caseId: "scenario_1_industrial_load_heatwave")`, so it names the business situation.

For each case the test:
1. runs the engine on the fixture's input (with the scheduling filter when `apply_scheduling` is true, checking the scheduled trade ids);
2. if the fixture expects an error, checks the engine refused with the same message;
3. otherwise compares every field of the statement, as `decimal`, with the expected value.

Amounts are decimal **strings** in the JSON so no precision is lost on the way in. `"4000.0000"` and `"4000"` are the same amount once parsed.

### 5.3 Counting the 91 domain tests

5 fixture-shape tests + 11 scenario cases + 72 real-day hours + 2 restatement tests + 1 clearing-table test = 91.

### 5.4 Red, then green

When this engine was written, the tests came first. The engine methods threw `NotImplementedException`, and 90 of 95 tests failed. The 5 that passed were the fixture-shape tests. After the engine was written, all passed. A test that passes before the code exists proves nothing, so seeing it fail first is part of the method. (The count was 95 then because one redundant test was removed later.)

## 6. The fixtures

Four files in `fixtures/golden/`, owned by this repo and first exported from a separate simulator:

| File | Cases |
|---|---|
| `settle_hour_scenarios.json` | 11: five engine scenarios and the slot-pricing cases, two of them expected errors |
| `settle_hour_real_days.json` | 72: every hour of three real IESO days |
| `restatement.json` | a prior case, a revised case and the expected delta |
| `is_scheduled.json` | 20 rows of the day-ahead clearing rule |

Each case has an `input` and either an `expected` statement or an `expected_error`.

## 7. Continuous integration and the database

- **CI** (`.github/workflows/ci.yml`) runs on pushes to `main` and on pull requests: restore, Release build, test. It is green on GitHub.
- **`docker-compose.yml`** starts PostgreSQL 17 for local work. The API connects to it, on host port 55432 (container port 5432). The user, password, database and volume are all named `engineeringlab`. They were renamed from `energytrade` on 2026-12-23, so a Docker volume made earlier under the old name is no longer used.

## 8. Exercises, with what actually happened

I ran these on the engine and then restored it.

**Exercise 1: flip the swap sign.** In `SettlementEngine.cs` change `rtForSwap - t.ContractPrice` to `t.ContractPrice - rtForSwap`.
Result: **3 tests failed**: `scenario_1_industrial_load_heatwave`, `slots_swap_settles_on_the_average` and one real-day hour (`real_evening_peak_1700`). Only one of the 72 real-day hours has a swap. A change in swap logic is caught by exactly the cases that use swaps, and no others.

**Exercise 2: change the rounding mode to `MidpointRounding.ToEven`.**
Result: **all 91 tests still passed.** This is a gap, not a success. No fixture value falls exactly half way, so the fixtures cannot tell the two rules apart. The rule exists in the code and the docs, but nothing tests it. A fixture with a half-way value is needed.

**Exercise 3: change the clearing rule `>=` to `>`** (a buy at exactly the clearing price would no longer clear).
Result: **1 test failed**: the clearing-table test. None of the settlement cases has a limit equal to the clearing price. A boundary is only protected if a case sits on it.

**Exercise 4 (not run): break the version check** in `CalculateRestatementDelta` by deleting the `<=` check. Which test should fail? Check your guess.

## 9. What is not here, and what comes next

Not built (as of 2026-12-23; stored statements, a corrected-file endpoint, idempotent repeats, lesson text and the `lesson` commands have since been built for lesson 8): versioned prices, the ledger, re-running a past day, authentication and the Dev Container.

Known gaps in the tests:
- no fixture with a half-way rounding value (exercise 2);
- no case on a clearing boundary in the settlement cases (exercise 3);
- no price-correction fixture, which pilot 1 needs;
- no tests for odd inputs such as negative volumes.

Next, in the lab's own plan: versioned prices, then restatement for a corrected price. `docs/04-decisions-and-risks.md` holds the current status.

## 10. Where to read more

| Question | File |
|---|---|
| What is the product? | `docs/01-product.md` |
| Which lessons are planned? | `docs/02-curriculum.md` |
| How will a learner's environment work? | `docs/03-environment.md` |
| What will a learner see? | `docs/05-learner-experience.md`, and the lesson 8 mockup in `lessons/008-late-meter-data/author/` |
| Why was it built this way? | `docs/reference-system/adr/` |
| Domain terms | `docs/reference-system/glossary.md` |
| What is decided and what is open? | `docs/04-decisions-and-risks.md` |
