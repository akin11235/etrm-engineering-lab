# Architecture (target)

This describes where the project is heading. Today only the skeleton exists: four empty layers, one health route and the
golden fixtures. Update this file as decisions are made and code lands.

## Shape

A **modular monolith** using Clean Architecture and DDD: one deployable application, with the domain split into modules
by business capability. It is not a set of microservices, and nothing here should be split into one before there is a
reason.

```
Api  →  Application  →  Domain
Api  →  Infrastructure  →  Application
```

| Project | Holds | May reference |
|---|---|---|
| `EnergyTrade.Domain` | Entities, value objects, domain rules. No framework, no I/O. | nothing |
| `EnergyTrade.Application` | Use cases, ports (interfaces) for storage and external systems | Domain |
| `EnergyTrade.Infrastructure` | EF Core, PostgreSQL, migrations, adapters for market data and messaging | Application |
| `EnergyTrade.Api` | REST endpoints, OpenAPI, authentication, composition root | Application, Infrastructure |

## Modules (namespaces, not yet projects)

Inside each layer, code is grouped by module. They become separate projects only when the boundaries are proven.

| Module | Stages it carries | Responsibility |
|---|---|---|
| `Commercial` | 1 Contract, 2 Trade capture | Participants, counterparties, contracts, trades and their history |
| `MarketData` | 3 | Prices from the operator: ingestion, validation, versions, provenance |
| `Positions` | 4, 5, 6 | Net positions, valuation, exposure |
| `Settlement` | 8, 9, 10, 11 | Meter data, settlement runs, restatements, reconciliation, the ledger |
| `Scheduling` | 7 | Offers, bids, clearing, schedules |

The numbers are the roadmap's lifecycle stages.

## Principles

- **The domain is pure.** Money is `decimal`; calculations are deterministic and testable without a database.
- **A contract is not a trade.** A contract sets commercial terms; trades are made under them.
- **History is kept.** Prices, meter readings, trades and rules are versioned. A past statement can be reproduced from
  what was known when it was produced. The ledger is append-only.
- **Settlement is idempotent.** Running it twice with the same inputs gives the same record, not a second one.
- **Ingestion is separate from calculation.** Market data arrives through an adapter and is stored with its source and
  version. The domain never reads a file or a URL.
- **UTC for timestamps,** with the market's delivery-hour meaning kept explicitly (the simulator's fixed UTC-5 is a known shortcut, not a rule).

## Verification

- **Golden fixtures** from the simulator pin the settlement engine to the reference results.
- **Unit tests** for domain rules; **integration tests** through the HTTP pipeline (`WebApplicationFactory`) and, later,
  against a real PostgreSQL.
- Warnings are errors, so analyzer findings fail the build.

## Not decided yet

- How to share the roadmap tracker with the simulator (see `roadmap.md`).
- Whether and when a frontend lives in this repo.
- The authentication approach.
- When messaging is introduced: SQS/SNS and EventBridge first, Kafka only if an event-streaming need is clear
  (`adr/0003-defer-kafka.md`).

## Local development

`docker compose up -d` starts PostgreSQL. Nothing connects to it yet.
