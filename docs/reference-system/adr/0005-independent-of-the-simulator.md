# 5. The workshop is independent of the simulator

**Status:** accepted, 2026-12-23

## Context

The C# reference system began as the engineered version of a separate Python simulator. Its settlement work was meant
to reproduce the simulator's results, so the simulator's golden fixtures were the proof, and the documents kept pointing
back to it as the authority. The workshop is a product. A learner or customer will not have the simulator, and the
expected results in a lesson cannot live in another repository.

## Decision

The workshop does not depend on the simulator for data, numbers, scenarios, documents or tooling. The four golden
fixture files and the eight scenario drafts were copied here once and are owned here. They are changed here, with a
reason recorded. The simulator is left as it is and is optional background reading.

## Consequences

- Lesson numbers come from fixtures in this repo, or from cases run in this repo's tests.
- Nothing is regenerated from the simulator. The fixtures' `generated_by` field records where they began.
- New fixtures are needed where none exist: a price correction for pilot 1, and risk limits for pilot 3.
- The fixtures contain real IESO prices. The operator's data terms are unchecked, so this repo stays private until they
  are checked.
- If the simulator and this repo's engine ever disagree, the tests in this repo decide, not the simulator.
