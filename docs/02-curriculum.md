# Curriculum

Five parts and 28 proposed lessons. Lessons 1 to 19 are the **core**. Lessons 20 to 27 extend it into enterprise and advanced engineering. Lesson 28 is out of scope until the core is proven.

"Part" is a group of lessons by topic, numbered 1 to 5. (A lesson also has a separate **help level**, Guided, Standard or Senior Dev, which is how much help the learner gets. The two are unrelated.) Parts 1 to 3 follow the order a transaction needs things: trustworthy data first, then settlement, then trading and risk.

## Part 1: Data integrity and foundations

Objective: trustworthy data and reproducible calculations.
Concepts: ingestion, validation, idempotency, versioning, temporal data, provenance, input lineage, reproducibility.

1. **Market data ingestion.** The market operator publishes hourly prices.
2. **Duplicate market publications.** The same publication arrives twice.
3. **Corrected market prices.** The operator republishes a price that was already published. *(Pilot 1)*
4. **Historical data reconstruction.** An operator asks what the system knew at an earlier point.
5. **Delivery periods and calendars.** Delivery intervals meet time-zone complexity.
6. **Calculation auditability.** An auditor questions how a historical result was produced.

## Part 2: Market operations and settlement

Objective: turn market commitments and physical measurements into financial obligations.
Concepts: state management, asynchronous processing, reconciliation, dependency tracking, calculation engines, transactions, recovery.

7. **Schedule management.** A participant submits a delivery schedule.
8. **Revised meter data after settlement.** Actual consumption arrives after settlement has run. *(Pilot 2)*
9. **Corrected meter readings.** A submitted reading is revised.
10. **Actual versus scheduled.** Actual consumption differs from the schedule.
11. **Settlement calculation.** Several charges and credits must be calculated.
12. **Failed settlement runs.** A calculation fails part-way.
13. **Settlement reconciliation.** Internal results differ from the operator's statement.

## Part 3: Trading, positions and risk

Objective: extend the system into commercial trading and portfolio management.
Concepts: domain modelling, lifecycle management, effective dating, aggregation, valuation, concurrency, locking, financial calculation.

14. **Trade capture.** A trader executes a power purchase agreement.
15. **Contract amendments.** A counterparty changes the terms.
16. **Position aggregation.** A trader needs combined exposure across trades.
17. **Mark-to-market valuation.** Market moves change the value of existing positions.
18. **Concurrent risk limits.** Several trades compete for the same remaining capacity. *(Pilot 3)*
19. **Hedging and swaps.** A financial instrument offsets physical exposure.

## Part 4: Enterprise processing and integration

Objective: bring in external dependencies and enterprise reliability needs.
Concepts: API contracts, adapters, retries, circuit breakers, outbox pattern, background workers, backpressure.

20. **External market-data integration.** A provider changes its API.
21. **External system failure.** An exchange or counterparty system is unavailable.
22. **Financial system integration.** Settlement results must reach an accounting system.
23. **Processing backlogs.** Incoming data exceeds processing capacity.

## Part 5: Advanced architecture and optimization

Objective: processing, performance and computation at scale.
Concepts: Kafka, partitioning, distributed coordination, eventual consistency, profiling, database optimization, bulk processing.

24. **Distributed settlement processing.** Thousands of settlements need recalculating.
25. **Concurrent processing.** Several workers process interdependent records.
26. **Settlement performance.** Deadlines are missed.
27. **Large-scale market data.** Historical datasets keep growing.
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
