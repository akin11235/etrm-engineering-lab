# The simulator

`etrm-settlement` (a sibling repository) is a single-participant teaching simulator of the IESO two-settlement market:
Python and FastAPI on the backend, React and TypeScript on the frontend, real IESO prices for November 2026. It is kept
as a learning tool, and it is the **reference implementation** for settlement.

## How the two projects relate

| | Simulator | EnergyTrade (this repo) |
|---|---|---|
| Purpose | Make each ETRM stage concrete and learn it | The main application |
| Roadmap track | Learn | Build and Prove |
| Stack | Python, FastAPI, React | C#, ASP.NET Core, PostgreSQL |
| Scope | One participant; no authentication; JSON snapshots | Multi-participant; real tables; AWS |

A rule of thumb: if the learning comes from seeing a concept work, it is built in the simulator. If it comes from
building it reliably (persistence, messaging, authentication, scale), it is built here.

## The golden fixtures

The simulator's settlement engine is pure and tested. Its inputs and outputs are exported to `fixtures/golden/`, and
this project's engine must reproduce them exactly. Regenerate them from the simulator:

```bash
# in etrm-settlement
PYTHONPATH=src python scripts/export_golden_fixtures.py --copy-to ../etrm-workshop/fixtures/golden
```

If the simulator's engine changes, regenerate, then update this project's engine and tests to match. The simulator's
test suite fails if its fixtures are out of date.

## What is not carried over

The simulator's shortcuts stay there: the browser-side auction, the JSON snapshot per session, the shared
`default` session, and the fixed UTC-5 clock for real days. See the simulator's `docs/architecture.md`.
