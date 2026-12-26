# Curriculum

Five parts and 28 proposed lessons. Lessons 1 to 19 are the **core**. Lessons 20 to 27 extend it into enterprise and advanced engineering. Lesson 28 is out of scope until the core is proven.

"Part" is a group of lessons by topic, numbered 1 to 5. (A lesson also has a separate **help level**, Guided, Standard or Senior Dev, which is how much help the learner gets, and an **infrastructure tier**, which is what it needs to run. The three are unrelated.) Parts 1 to 3 follow the order a transaction needs things: trustworthy data first, then settlement, then trading and risk.

## Infrastructure tiers

**Provisional, written 2026-12-26.** A tier says what has to exist at run time for a lesson. It is separate from the Part (the topic) and from the help level (how much support). Tiers are for authors and planning. A learner sees only whether a lesson runs in their browser or on their own machine, never a tier number. The curriculum stays in business order. It is not regrouped by tier.

| Tier | What it is | Where it runs | Status |
|---|---|---|---|
| **1. Code** | A small exercise on logic only: calculations, validation, rules. No database. It can keep state inside one run, but nothing survives between runs. | In the browser. How it executes is undecided (see the decision in [04-decisions-and-risks.md](04-decisions-and-risks.md)). | Not built. After the pilot. |
| **2. Data** | Tier 1 plus a small database. The point is storing, versioning and querying records. | Local first. Browser possible if SQLite is enough. The engine (SQLite or PostgreSQL) is set per lesson. | Not built. |
| **3. Application** | A whole real application: database, migrations, concurrency and the Simulator. | The learner's machine (a download). | **Built for lesson 8.** |
| **4. Systems** | Several services, a message broker and workers, with failures injected. | The learner's machine, several containers. | Not built. Memory needs unmeasured. |

**These assignments are provisional.** Only 9 of the 27 lessons have a scenario, so for the other 18 the real engineering subject is not fixed, and a lesson can change tier once its scenario is written. Lesson 24 is the current candidate for Tier 4, and its tier depends on whether Kafka and distributed coordination are genuinely needed. Lesson 25 defaults to Tier 3 and moves to Tier 4 only if its objective needs coordination across services that run independently. Lessons 4, 6 and 15 are Tier 2 with the engine still to decide.

| Tier | Lessons | Count |
|---|---|---|
| 1 | 1, 2, 5, 7, 10, 11, 13, 14, 16, 17, 19, 20, 21 | 13 |
| 2 | 4, 6, 15 | 3 |
| 3 | 3, 8, 9, 12, 18, 22, 23, 25, 26, 27 | 10 |
| 4 | 24 | 1 |

**Lessons against tiers.** One row per lesson. Provisional, like the tiers above. "Scenario" says whether a scenario is drafted (see the list below).

| # | Lesson | Part | Tier | Scenario | Needs to run | Why this tier |
|---|---|---|---|---|---|---|
| 1 | Market data ingestion | 1 | 1 | No | Compiler, tests | Parse and validate a price file. Pure logic. |
| 2 | Duplicate market publications | 1 | 1 | Yes | Compiler, tests | An in-memory idempotent processor introduces the idea. The database version is lesson 8. |
| 3 | Corrected market prices | 1 | 3 | Yes | App, PostgreSQL | Immutable versions, lineage and transactions. Pilot 1. |
| 4 | Historical data reconstruction | 1 | 2 | No | Compiler, database (engine to decide) | "What did we know then" is a query over versioned rows. |
| 5 | Delivery periods and calendars | 1 | 1 | Yes | Compiler, tests | The 25-hour day is pure date logic. |
| 6 | Calculation auditability | 1 | 2 | No | Compiler, database (engine to decide) | Needs stored inputs and outputs to explain a result. |
| 7 | Schedule management | 2 | 1 | No | Compiler, tests | Validation and state rules. |
| 8 | Revised meter data after settlement | 2 | 3 | Yes, built | App, PostgreSQL, Simulator | Unique index, migration and concurrency. Pilot 2. |
| 9 | Corrected meter readings | 2 | 3 | Yes | App, PostgreSQL, Simulator | Extends the lesson 8 application, so it is cheap to author. |
| 10 | Actual versus scheduled | 2 | 1 | No | Compiler, tests | The imbalance calculation, which the engine already has. |
| 11 | Settlement calculation | 2 | 1 | No | Compiler, tests | The engine and its golden fixtures. Best first Tier 1 candidate. |
| 12 | Failed settlement runs | 2 | 3 | Yes (closest fit) | App, PostgreSQL | Partial failure, transactions and idempotent re-runs. |
| 13 | Settlement reconciliation | 2 | 1 | Yes | Compiler, tests | Compare two statements with tolerances. Tier 2 if it needs stored statements. |
| 14 | Trade capture | 3 | 1 | No | Compiler, tests | Domain model and validation. |
| 15 | Contract amendments | 3 | 2 | Yes | Compiler, database (engine to decide) | Effective-dated terms on stored trades. |
| 16 | Position aggregation | 3 | 1 | No | Compiler, tests | Grouping and totals. |
| 17 | Mark-to-market valuation | 3 | 1 | No | Compiler, tests | A valuation calculation. |
| 18 | Concurrent risk limits | 3 | 3 | No | App, PostgreSQL | Needs real isolation levels and a real race. Pilot 3. |
| 19 | Hedging and swaps | 3 | 1 | No | Compiler, tests | The engine already has swap P&L. |
| 20 | External market-data integration | 4 | 1 | No | Compiler, tests | An adapter against stubbed responses. |
| 21 | External system failure | 4 | 1 | No | Compiler, tests | Retries and circuit breakers with a fake clock. |
| 22 | Financial system integration | 4 | 3 | No | App, PostgreSQL, background worker | Outbox pattern: database plus a worker. |
| 23 | Processing backlogs | 4 | 3 | No | App, PostgreSQL, background worker | A queue and workers, with backpressure. |
| 24 | Distributed settlement processing | 5 | 4 | No | Several services, broker, database | Candidate only. Tier 4 if Kafka and partitioning are genuinely the objective. |
| 25 | Concurrent processing | 5 | 3 | No | App, PostgreSQL, several workers | Default Tier 3. Tier 4 only if it needs independently running services. |
| 26 | Settlement performance | 5 | 3 | Yes | App, PostgreSQL with volume | Real database volume and measurements. A shared sandbox would make timings noisy. |
| 27 | Large-scale market data | 5 | 3 | No | App, PostgreSQL with volume | Large datasets and bulk loading. Memory and dataset size still to define. |

**Pairs: a concept first, then the full lab.** Lesson 2 (Tier 1) then lesson 8 (Tier 3) on idempotency, and lesson 21 (Tier 1) then lesson 22 (Tier 3) on failure handling. Two more pairs, for data corrections and concurrency, are only ideas: they would be new exercises that are not planned or scoped. Lesson 8 must stand alone for a learner who skips the Tier 1 exercise.

**What the lessons need from the database.** Use a real PostgreSQL where the database's guarantees are the subject: unique constraints under concurrent writers, transactions, isolation and locking, migrations, query plans and bulk loading (lessons 3, 8, 9, 12, 18, 22, 26, 27). Use in-memory data or JSON fixtures where the lesson is about logic (most of Tier 1). SQLite is a candidate for the Tier 2 lessons about querying versioned data (4, 6, 15). It is not a substitute for PostgreSQL where concurrency or server behaviour is the point. Do not force portability where it weakens the exercise. A lesson that uses SQLite must say so, and say where PostgreSQL behaves differently.

**Build order.** (1) Finish lesson 8: push, cold run, download site. (2) A spike on Tier 1 execution, and on SQLite for Tier 2. (3) One Tier 1 exercise from the existing settlement engine, probably lesson 11 or 5. (4) More lessons only after learners show they want them.

## Part 1: Data integrity and foundations

Objective: trustworthy data and reproducible calculations.
Concepts: ingestion, validation, idempotency, versioning, temporal data, provenance, input lineage, reproducibility.

1. **Market data ingestion.** *(Tier 1)* The market operator publishes hourly prices.
2. **Duplicate market publications.** *(Tier 1)* The same publication arrives twice.
3. **Corrected market prices.** *(Tier 3)* The operator republishes a price that was already published. *(Pilot 1)*
4. **Historical data reconstruction.** *(Tier 2)* An operator asks what the system knew at an earlier point.
5. **Delivery periods and calendars.** *(Tier 1)* Delivery intervals meet time-zone complexity.
6. **Calculation auditability.** *(Tier 2)* An auditor questions how a historical result was produced.

## Part 2: Market operations and settlement

Objective: turn market commitments and physical measurements into financial obligations.
Concepts: state management, asynchronous processing, reconciliation, dependency tracking, calculation engines, transactions, recovery.

7. **Schedule management.** *(Tier 1)* A participant submits a delivery schedule.
8. **Revised meter data after settlement.** *(Tier 3)* Actual consumption arrives after settlement has run. *(Pilot 2)*
9. **Corrected meter readings.** *(Tier 3)* A submitted reading is revised.
10. **Actual versus scheduled.** *(Tier 1)* Actual consumption differs from the schedule.
11. **Settlement calculation.** *(Tier 1)* Several charges and credits must be calculated.
12. **Failed settlement runs.** *(Tier 3)* A calculation fails part-way.
13. **Settlement reconciliation.** *(Tier 1)* Internal results differ from the operator's statement.

## Part 3: Trading, positions and risk

Objective: extend the system into commercial trading and portfolio management.
Concepts: domain modelling, lifecycle management, effective dating, aggregation, valuation, concurrency, locking, financial calculation.

14. **Trade capture.** *(Tier 1)* A trader executes a power purchase agreement.
15. **Contract amendments.** *(Tier 2)* A counterparty changes the terms.
16. **Position aggregation.** *(Tier 1)* A trader needs combined exposure across trades.
17. **Mark-to-market valuation.** *(Tier 1)* Market moves change the value of existing positions.
18. **Concurrent risk limits.** *(Tier 3)* Several trades compete for the same remaining capacity. *(Pilot 3)*
19. **Hedging and swaps.** *(Tier 1)* A financial instrument offsets physical exposure.

## Part 4: Enterprise processing and integration

Objective: bring in external dependencies and enterprise reliability needs.
Concepts: API contracts, adapters, retries, circuit breakers, outbox pattern, background workers, backpressure.

20. **External market-data integration.** *(Tier 1)* A provider changes its API.
21. **External system failure.** *(Tier 1)* An exchange or counterparty system is unavailable.
22. **Financial system integration.** *(Tier 3)* Settlement results must reach an accounting system.
23. **Processing backlogs.** *(Tier 3)* Incoming data exceeds processing capacity.

## Part 5: Advanced architecture and optimization

Objective: processing, performance and computation at scale.
Concepts: Kafka, partitioning, distributed coordination, eventual consistency, profiling, database optimization, bulk processing.

24. **Distributed settlement processing.** *(Tier 4)* Thousands of settlements need recalculating.
25. **Concurrent processing.** *(Tier 3)* Several workers process interdependent records.
26. **Settlement performance.** *(Tier 3)* Deadlines are missed.
27. **Large-scale market data.** *(Tier 3)* Historical datasets keep growing.
28. **Market optimization.** *Out of scope for now.* Mathematical optimization of generation, consumption or trading is a different discipline. Revisit only after the core is proven.

## Scenarios behind the lessons

Eight scenarios were first drafted in a separate simulator, each as situation, problem, constraints, response and
verification. They are copied here as the raw material for lessons, and this repo owns them from now on.

| Scenario | Lesson |
|---|---|
| The corrected market price | 3 Corrected market prices (pilot 1) |
| The file that arrives twice | 2 Duplicate market publications |
| The 25-hour day | 5 Delivery periods and calendars |
| The meter correction | 8 Revised meter data after settlement (pilot 2), 9 Corrected meter readings |
| Our statement and the operator's disagree | 13 Settlement reconciliation |
| The settlement that runs twice | 12 Failed settlement runs (the closest fit; it is really about idempotent re-runs) |
| The contract changes its price | 15 Contract amendments |
| Settlement is getting slow | 26 Settlement performance |

Eighteen of the 27 lessons have no scenario yet: 1, 4, 6, 7, 10, 11, 14, 16, 17, 18, 19, 20 to 25 and 27. That includes pilot 3
(concurrent risk limits). A scenario has to be written, with its expected numbers, before each of those lessons.

## The three pilot lessons

The format is tested with three substantial lessons before any platform is built. They cover different engineering problems on purpose.

| Pilot | Business scenario | Engineering subjects | Notes |
|---|---|---|---|
| 1. Corrected prices and settlement restatement (lesson 3) | The operator corrects a published day-ahead price after a statement was generated | Immutable versioning, calculation lineage, targeted recalculation, determinism, restatement, idempotency, transactions | No fixture exercises a price correction yet. By hand, not run: 100 MWh whose day-ahead price moves from 40 to 42 changes the day-ahead charge by 200. Run it and add it as a fixture before lesson text uses it |
| 2. Revised meter data after settlement and recalculation (lesson 8) | Actual readings arrive after settlement completed | Ingestion, validation, reconciliation, dependency tracking, replay, idempotency, historical recalculation | `restatement.json` is a checked case: a reading of 100 MWh corrected to 104 changes net settlement from 4,000 to 4,200, a delta of +200 |
| 3. Concurrent trades and risk limits (lesson 18) | Two traders use the same remaining risk capacity | Isolation levels, concurrent updates, locking, consistency, race conditions | New: no scenario exists yet and the reference system has no risk limits. Needs a limits table first, and a deterministic way to test concurrency. Do not run it first |

Expected answers come from the golden fixtures in this repo, not from numbers typed into lesson text. Pilot 2's comes from `restatement.json`. Pilot 1 needs a new fixture for a price correction.

Market claims in lessons 3, 5 and 8 are **unchecked**: how the operator actually republishes prices, how 23 and 25 hour days are treated, and when revised meter data is accepted. Verify against the operator's own rules before writing lesson text.
