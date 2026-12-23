# 4. The reference system lives inside the lab repository

**Status:** accepted, 2026-12-22. The last sentence of the decision, about the simulator staying the source of the fixtures, is superseded by [ADR 0005](0005-independent-of-the-simulator.md).

## Context

The C# reference system began as a skeleton in a separate repository, `energytrade` (one commit, no domain code, never
pushed). ETRM Engineering Lab is now the priority, and its lessons are cut from this reference system. Two repositories would
mean keeping code, fixtures and lessons in step across a boundary, before the pilot has shown that the lesson format
works.

## Decision

Build the reference system inside `etrm-engineering-lab`. The skeleton, the golden fixtures, the CI workflow and the decision
records moved here. `etrm-engineering-lab` has no dependency on `energytrade` or on the simulator at build or run time. The
simulator remains the source of the golden fixtures, which are exported into this repo and committed.

## Consequences

- One repository, one history, one CI. A lesson's start state, solution and tests sit beside the code they use.
- `energytrade` is no longer the main project. It is left as it was and is not developed further.
- The reference system is built in slices that lessons need, not as a whole application first.
- The simulator's roadmap still describes the full build order. Where it says "this project" or "the C# module", that
  now means this repository.
- Fixtures contain real IESO prices. The operator's data terms are unchecked, so keep this repository private until they are.
