# The separate simulator

`etrm-simulator` (a sibling repository, earlier named `etrm-settlement`) is a single-participant teaching simulator of the IESO two-settlement market:
Python and FastAPI on the backend, React and TypeScript on the frontend. It teaches how the market works. This
repository is independent of it (see [ADR 0005](adr/0005-independent-of-the-simulator.md)).

## What this repo took from it, once

| Taken | Where it lives now |
|---|---|
| Four golden fixture files (settlement cases, real days, a restatement, the day-ahead scheduling rule) | `fixtures/golden/`, owned here |
| Eight scenario drafts | `docs/02-curriculum.md`, owned here |
| The sign convention (positive means the account owes) | `docs/reference-system/glossary.md` |

Nothing at build or run time reads from the simulator. If the simulator changes, nothing here changes with it.

## How the two differ

| | Simulator | This repo |
|---|---|---|
| Purpose | Learn how the market works | Learn to engineer ETRM systems |
| Stack | Python, FastAPI, React | C#, ASP.NET Core, PostgreSQL |
| Scope | One participant; no authentication; JSON snapshots | Multi-participant; real tables; AWS later |

The simulator's shortcuts are not carried over: the browser-side auction, the JSON snapshot per session, the shared
`default` session and the fixed UTC-5 clock for real days. Its market descriptions were never checked against the
operator's rules, so treat them as unchecked.
